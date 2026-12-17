using GeoAssets.Api.Data;
using GeoAssets.Api.Features.Categories.Rules;
using GeoAssets.Api.Infrastructure;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GeoAssets.Api.Features.Categories;

/// <summary>
/// <c>/api/categories</c> of api-contract v1.4 (FR-17, FR-18, R-04; task-specs T-06 and its build decisions Q1–Q8):
/// list for every signed-in user, add / edit / delete for admins. Uniqueness per language — Arabic on
/// <c>ArabicText.Normalise(name_ar)</c>, English case-insensitive (citext) — is checked before saving and enforced
/// by the unique indexes, so a concurrent duplicate also ends as 409 <c>CATEGORY_NAME_TAKEN</c>.
/// </summary>
public static class CategoryEndpoints
{
    public sealed record CategoryRequest(string? NameAr, string? NameEn);

    /// <summary>The <c>Category</c> DTO; <c>assetCount</c> counts active assets only (task-specs T-06).</summary>
    public sealed record CategoryResponse(int Id, string NameAr, string NameEn, int AssetCount);

    private const string ArabicIndex = "ix_categories_name_ar_norm";
    private const string EnglishIndex = "ix_categories_name_en";

    public static IEndpointRouteBuilder MapCategoryEndpoints(this IEndpointRouteBuilder app)
    {
        const string path = "/api/categories";
        app.MapGet(path, ListAsync)
            .Produces<CategoryResponse[]>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        app.MapPost(path, CreateAsync).RequireAuthorization(AuthSetup.AdminPolicy)
            .Accepts<CategoryRequest>("application/json")
            .Produces<CategoryResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);
        app.MapPut(path + "/{id:int}", UpdateAsync).RequireAuthorization(AuthSetup.AdminPolicy)
            .Accepts<CategoryRequest>("application/json")
            .Produces<CategoryResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        app.MapDelete(path + "/{id:int}", DeleteAsync).RequireAuthorization(AuthSetup.AdminPolicy)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return app;
    }

    /// <summary>Oldest first (task-specs T-06 Q7).</summary>
    private static async Task<IResult> ListAsync(AppDbContext db, CancellationToken cancel) =>
        Results.Ok(await Responses(db, db.Categories.OrderBy(c => c.Id)).ToListAsync(cancel));

    private static async Task<IResult> CreateAsync(CategoryRequest request, AppDbContext db, CancellationToken cancel)
    {
        var (names, errors) = CategoryNameRule.Check(request.NameAr, request.NameEn);
        if (names is null) return Problems.FieldErrors(StatusCodes.Status400BadRequest, errors);

        var category = new Category();
        Apply(category, names);
        if (await SaveAsync(db, category, isNew: true, cancel) is { } taken) return taken;

        var created = await Responses(db, db.Categories.Where(c => c.Id == category.Id)).SingleAsync(cancel);
        return Results.Created($"/api/categories/{category.Id}", created);
    }

    private static async Task<IResult> UpdateAsync(int id, CategoryRequest request, AppDbContext db, CancellationToken cancel)
    {
        var category = await db.Categories.SingleOrDefaultAsync(c => c.Id == id, cancel);
        if (category is null) return NotFound;
        var (names, errors) = CategoryNameRule.Check(request.NameAr, request.NameEn);
        if (names is null) return Problems.FieldErrors(StatusCodes.Status400BadRequest, errors);

        Apply(category, names);
        if (await SaveAsync(db, category, isNew: false, cancel) is { } taken) return taken;

        return Results.Ok(await Responses(db, db.Categories.Where(c => c.Id == id)).SingleAsync(cancel));
    }

    /// <summary>
    /// R-04 / FR-18: refused while any asset, active or archived, references the category; the FK (ON DELETE
    /// RESTRICT) catches an asset added between the check and the delete.
    /// </summary>
    private static async Task<IResult> DeleteAsync(int id, AppDbContext db, CancellationToken cancel)
    {
        var category = await db.Categories.SingleOrDefaultAsync(c => c.Id == id, cancel);
        if (category is null) return NotFound;
        if (await InUseAsync(db, id, cancel) is { } inUse) return inUse;

        db.Categories.Remove(category);
        try
        {
            await db.SaveChangesAsync(cancel);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            db.ChangeTracker.Clear();
            return await InUseAsync(db, id, cancel) ?? throw error;
        }
        return Results.NoContent();
    }

    private static IQueryable<CategoryResponse> Responses(AppDbContext db, IQueryable<Category> categories) =>
        categories.AsNoTracking().Select(c => new CategoryResponse(
            c.Id, c.NameAr, c.NameEn, db.Assets.Count(a => a.CategoryId == c.Id && !a.IsArchived)));

    private static void Apply(Category category, CategoryNameRule.Names names)
    {
        category.NameAr = names.Ar;
        category.NameArNorm = ArabicText.Normalise(names.Ar);
        category.NameEn = names.En;
    }

    /// <summary>Saves, or returns 409 <c>CATEGORY_NAME_TAKEN</c> listing every field whose name another category uses.</summary>
    private static async Task<IResult?> SaveAsync(AppDbContext db, Category category, bool isNew, CancellationToken cancel)
    {
        if (await TakenAsync(db, category, cancel) is { } taken) return taken;
        if (isNew) db.Categories.Add(category);
        try
        {
            await db.SaveChangesAsync(cancel);
            return null;
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
                                              {
                                                  SqlState: PostgresErrorCodes.UniqueViolation,
                                                  ConstraintName: ArabicIndex or EnglishIndex,
                                              } unique)
        {
            // A concurrent save took the name after the check above.
            var field = unique.ConstraintName == ArabicIndex ? CategoryNameRule.ArabicField : CategoryNameRule.EnglishField;
            return NameTaken([field]);
        }
    }

    private static async Task<IResult?> TakenAsync(AppDbContext db, Category category, CancellationToken cancel)
    {
        var others = db.Categories.AsNoTracking().Where(c => c.Id != category.Id);
        var fields = new List<string>();
        if (await others.AnyAsync(c => c.NameArNorm == category.NameArNorm, cancel)) fields.Add(CategoryNameRule.ArabicField);
        if (await others.AnyAsync(c => c.NameEn == category.NameEn, cancel)) fields.Add(CategoryNameRule.EnglishField); // citext
        return fields.Count == 0 ? null : NameTaken(fields);
    }

    private static IResult NameTaken(IEnumerable<string> fields) =>
        Problems.FieldErrors(StatusCodes.Status409Conflict,
            fields.ToDictionary(f => f, _ => new[] { ErrorCodes.CategoryNameTaken }));

    private static async Task<IResult?> InUseAsync(AppDbContext db, int id, CancellationToken cancel)
    {
        var count = await db.Assets.CountAsync(a => a.CategoryId == id, cancel); // active and archived
        return count == 0
            ? null
            : Problems.Result(StatusCodes.Status409Conflict, ErrorCodes.CategoryInUse, new Dictionary<string, object> { ["count"] = count });
    }

    /// <summary>Unknown id → 404 with <c>INVALID_VALUE</c> (task-specs T-06 Q6).</summary>
    private static readonly IResult NotFound = Problems.Result(StatusCodes.Status404NotFound, ErrorCodes.InvalidValue);
}
