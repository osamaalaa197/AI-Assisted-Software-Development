using System.Security.Claims;
using GeoAssets.Api.Data;
using GeoAssets.Api.Features.Users.Rules;
using GeoAssets.Api.Infrastructure;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Api.Shared.Sessions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GeoAssets.Api.Features.Users;

/// <summary>
/// <c>/api/users</c> of api-contract v1.4, Admin only (FR-04–FR-08, R-05; task-specs T-07 and its build decisions
/// Q1–Q9). No delete endpoint (FR-05). Changes to role, active state or password give the user a new stamp and revoke
/// all of their sessions (<see cref="SessionRevocation"/>), so the change applies on their next request (FR-08).
/// </summary>
public static class UsersEndpoints
{
    public static IEndpointRouteBuilder MapUsersEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/api").RequireAuthorization(AuthSetup.AdminPolicy)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
        admin.MapGet("/users", ListAsync).Produces<UserResponse[]>();
        admin.MapPost("/users", CreateAsync).Accepts<CreateUserRequest>("application/json")
            .Produces<UserResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);
        admin.MapPut("/users/{id:int}", UpdateAsync).Accepts<UpdateUserRequest>("application/json")
            .Produces<UserResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        admin.MapPost("/users/{id:int}/deactivate", DeactivateAsync)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        admin.MapPost("/users/{id:int}/activate", ActivateAsync)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
        admin.MapPut("/users/{id:int}/password", SetPasswordAsync).Accepts<SetPasswordRequest>("application/json")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);
        return app;
    }

    /// <summary>DTO <c>User</c> (api-contract §Response shapes): never the hash, stamp or sessions.</summary>
    public sealed record UserResponse(int Id, string FullName, string Username, string Role, bool IsActive, DateTime CreatedAt);

    public sealed record CreateUserRequest(string? FullName, string? Username, string? Role, string? Password);

    public sealed record UpdateUserRequest(string? FullName, string? Username, string? Role);

    public sealed record SetPasswordRequest(string? Password);

    private static UserResponse ToResponse(User u) => new(u.Id, u.FullName, u.Username, u.Role, u.IsActive, u.CreatedAt);

    /// <summary>Every user, active and inactive, oldest first; no paging (≤ 50 users, NFR-03; T-07 Q5).</summary>
    private static async Task<IResult> ListAsync(AppDbContext db, CancellationToken cancel) =>
        Results.Ok(await db.Users.AsNoTracking()
            .OrderBy(u => u.CreatedAt).ThenBy(u => u.Id)
            .Select(u => new UserResponse(u.Id, u.FullName, u.Username, u.Role, u.IsActive, u.CreatedAt))
            .ToListAsync(cancel));

    private static async Task<IResult> CreateAsync(CreateUserRequest request, AppDbContext db,
        IPasswordHasher<User> hasher, CancellationToken cancel)
    {
        var input = UserInput.ValidateCreate(request.FullName, request.Username, request.Role, request.Password);
        if (input.Errors.Count > 0) return Problems.FieldErrors(input.Errors);

        var user = new User
        {
            FullName = input.FullName,
            Username = request.Username!,
            Role = request.Role!,
            IsActive = true,
            SecurityStamp = Guid.NewGuid(),
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password!);
        db.Users.Add(user);
        if (!await TrySaveAsync(db, cancel)) return UsernameTaken;
        await db.Entry(user).ReloadAsync(cancel); // created_at is set by the database
        return Results.Created($"/api/users/{user.Id}", ToResponse(user));
    }

    private static async Task<IResult> UpdateAsync(int id, UpdateUserRequest request, ClaimsPrincipal actor,
        AppDbContext db, TimeProvider clock, CancellationToken cancel)
    {
        var input = UserInput.ValidateUpdate(request.FullName, request.Username, request.Role);
        if (input.Errors.Count > 0) return Problems.FieldErrors(input.Errors);

        await using var tx = await db.Database.BeginTransactionAsync(cancel);
        await UsersLock.TakeAsync(db, cancel);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, cancel);
        if (user is null) return Results.NotFound();

        var refused = AdminRules.CheckUpdate(ActorId(actor), id, user.Role, request.Role!, user.IsActive,
            await OtherActiveAdminsAsync(db, id, cancel));
        if (refused is not null) return Unprocessable(refused);

        var revoke = AdminRules.UpdateRevokesSessions(user.Role, request.Role!);
        user.FullName = input.FullName;
        user.Username = request.Username!;
        user.Role = request.Role!;
        if (!await TrySaveAsync(db, cancel)) return UsernameTaken;
        if (revoke) await SessionRevocation.RevokeAllAsync(db, id, clock.GetUtcNow().UtcDateTime, cancel);
        await tx.CommitAsync(cancel);
        return Results.Ok(ToResponse(user));
    }

    private static async Task<IResult> DeactivateAsync(int id, ClaimsPrincipal actor, AppDbContext db, TimeProvider clock,
        CancellationToken cancel)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancel);
        await UsersLock.TakeAsync(db, cancel);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, cancel);
        if (user is null) return Results.NotFound();

        var refused = AdminRules.CheckDeactivate(ActorId(actor), id, user.Role, user.IsActive,
            await OtherActiveAdminsAsync(db, id, cancel));
        if (refused is not null) return Unprocessable(refused);
        if (!user.IsActive) return Results.NoContent(); // already inactive: nothing changes (Q6)

        user.IsActive = false;
        await db.SaveChangesAsync(cancel);
        await SessionRevocation.RevokeAllAsync(db, id, clock.GetUtcNow().UtcDateTime, cancel);
        await tx.CommitAsync(cancel);
        return Results.NoContent();
    }

    private static async Task<IResult> ActivateAsync(int id, AppDbContext db, TimeProvider clock, CancellationToken cancel)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancel);
        await UsersLock.TakeAsync(db, cancel);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, cancel);
        if (user is null) return Results.NotFound();
        if (user.IsActive) return Results.NoContent(); // already active: nothing changes (Q6)

        user.IsActive = true;
        await db.SaveChangesAsync(cancel);
        await SessionRevocation.RevokeAllAsync(db, id, clock.GetUtcNow().UtcDateTime, cancel);
        await tx.CommitAsync(cancel);
        return Results.NoContent();
    }

    /// <summary>FR-06: any user, the admin themselves included — then their own sessions end too (Q6).</summary>
    private static async Task<IResult> SetPasswordAsync(int id, SetPasswordRequest request, AppDbContext db,
        IPasswordHasher<User> hasher, TimeProvider clock, CancellationToken cancel)
    {
        if (!UserInput.IsValidPassword(request.Password))
        {
            return Problems.FieldErrors(new Dictionary<string, string> { ["password"] = ErrorCodes.InvalidValue });
        }

        await using var tx = await db.Database.BeginTransactionAsync(cancel);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, cancel);
        if (user is null) return Results.NotFound();

        user.PasswordHash = hasher.HashPassword(user, request.Password!);
        await db.SaveChangesAsync(cancel);
        await SessionRevocation.RevokeAllAsync(db, id, clock.GetUtcNow().UtcDateTime, cancel);
        await tx.CommitAsync(cancel);
        return Results.NoContent();
    }

    private static Task<int> OtherActiveAdminsAsync(AppDbContext db, int targetId, CancellationToken cancel) =>
        db.Users.CountAsync(u => u.Id != targetId && u.IsActive && u.Role == UserRoles.Admin, cancel);

    private static int ActorId(ClaimsPrincipal actor) =>
        int.Parse(actor.FindFirstValue(ClaimTypes.NameIdentifier)!, System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Saves; false when the username is taken in any letter case (unique citext index, C-02).</summary>
    private static async Task<bool> TrySaveAsync(AppDbContext db, CancellationToken cancel)
    {
        try
        {
            await db.SaveChangesAsync(cancel);
            return true;
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    private static readonly IResult UsernameTaken = Problems.Result(StatusCodes.Status409Conflict, ErrorCodes.UsernameTaken);

    private static IResult Unprocessable(string code) => Problems.Result(StatusCodes.Status422UnprocessableEntity, code);
}
