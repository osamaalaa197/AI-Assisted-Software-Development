using System.Globalization;
using GeoAssets.Api.Data;
using GeoAssets.Api.Features.Assets.Rules;
using GeoAssets.Api.Infrastructure;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GeoAssets.Api.Features.Assets;

/// <summary>
/// <c>/api/assets</c> of api-contract v1.4 (FR-09–FR-13, FR-15, FR-20, FR-22, FR-28, R-01–R-03; task-specs T-08):
/// create and edit for admins, read for every signed-in user. The asset number and registration date come from the
/// database; the location is accepted only inside the KSA boundary (ADR-008); edits carry the <c>version</c> (xmin)
/// read with the asset and end as 409 <c>CONFLICT</c> when someone else saved first (TC-082).
/// </summary>
public static class AssetEndpoints
{
    public sealed class CreateAssetForm
    {
        public string? Name { get; set; }
        public int? CategoryId { get; set; }
        public string? Status { get; set; }
        public string? Lat { get; set; }
        public string? Lng { get; set; }
        public string? Notes { get; set; }
    }

    public sealed class UpdateAssetForm
    {
        public string? Name { get; set; }
        public int? CategoryId { get; set; }
        public string? Status { get; set; }
        public string? Lat { get; set; }
        public string? Lng { get; set; }
        public string? Notes { get; set; }
        public uint? Version { get; set; }
    }

    public sealed record CategoryRef(int Id, string NameAr, string NameEn);

    /// <summary>
    /// The <c>Asset</c> DTO (api-contract v1.4 §DTOs) plus <c>version</c>, the <c>xmin</c> the edit form sends back
    /// with PUT (AI Lead decision, T-08 Q1). Coordinates are rounded to 7 decimals here only, never on input or storage.
    /// </summary>
    public sealed record AssetResponse(
        long Id, string AssetNumber, string Name, CategoryRef Category, string Status,
        double Lat, double Lng, string? Notes, DateTime RegisteredAt, DateTime UpdatedAt,
        bool HasPhoto, uint Version);

    public sealed record NearbyItem(long Id, string AssetNumber, string Name, double DistanceM);

    /// <summary>
    /// The answer of <c>GET /assets/nearby</c> (api-contract v1.4): the inside check is built in T-08, the
    /// <c>nearby</c> list is filled by T-10 (task-specs D-39), so it is always empty here.
    /// </summary>
    public sealed record NearbyResponse(bool InsideKsa, NearbyItem[] Nearby);

    public static IEndpointRouteBuilder MapAssetEndpoints(this IEndpointRouteBuilder app)
    {
        const string path = "/api/assets";
        app.MapGet(path + "/{id:long}", GetAsync)
            .Produces<AssetResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
        app.MapGet(path + "/nearby", NearbyAsync).RequireAuthorization(AuthSetup.AdminPolicy)
            .Produces<NearbyResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
        app.MapPost(path, CreateAsync).RequireAuthorization(AuthSetup.AdminPolicy)
            .Accepts<CreateAssetForm>("multipart/form-data")
            .Produces<AssetResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        app.MapPut(path + "/{id:long}", UpdateAsync).RequireAuthorization(AuthSetup.AdminPolicy)
            .Accepts<UpdateAssetForm>("multipart/form-data")
            .Produces<AssetResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        return app;
    }

    private static async Task<IResult> GetAsync(long id, AppDbContext db, CancellationToken cancel)
    {
        var asset = await db.Assets.AsNoTracking().Include(a => a.Category)
            .SingleOrDefaultAsync(a => a.Id == id && !a.IsArchived, cancel);
        return asset is null ? AssetNotFound : Results.Ok(ToResponse(asset));
    }

    /// <summary>
    /// Inside check for the map and the asset form (FR-22, FR-26; task-specs T-08 part 2). Coordinates arrive as
    /// text so a non-numeric value is reported as <c>INVALID_COORDINATE</c> like a missing or out-of-range one
    /// (TC-077). Without <c>categoryId</c> only <c>insideKsa</c> is answered; the <c>nearby</c> list is T-10.
    /// </summary>
    private static async Task<IResult> NearbyAsync(
        string? lat, string? lng, string? categoryId, string? excludeId,
        AppDbContext db, CancellationToken cancel)
    {
        var errors = new Dictionary<string, string[]>();
        var latitude = AssetInput.Coordinate(lat, -90, 90);
        var longitude = AssetInput.Coordinate(lng, -180, 180);
        if (latitude is null) errors["lat"] = [ErrorCodes.InvalidCoordinate];
        if (longitude is null) errors["lng"] = [ErrorCodes.InvalidCoordinate];

        int? parsedCategoryId = null;
        if (categoryId is not null)
        {
            if (int.TryParse(categoryId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && id > 0)
                parsedCategoryId = id;
            else
                errors["categoryId"] = [ErrorCodes.InvalidValue];
        }

        if (excludeId is not null &&
            !(long.TryParse(excludeId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var excluded) && excluded > 0))
            errors["excludeId"] = [ErrorCodes.InvalidValue];

        if (parsedCategoryId is int category && !await CategoryExistsAsync(db, category, cancel))
            errors["categoryId"] = [ErrorCodes.InvalidValue];

        if (errors.Count > 0) return Problems.FieldErrors(StatusCodes.Status400BadRequest, errors);

        var inside = await InsideKsaAsync(db, new GeoPoint(latitude!.Value, longitude!.Value), cancel);
        return Results.Ok(new NearbyResponse(inside, []));
    }

    private static async Task<IResult> CreateAsync(
        [FromForm] CreateAssetForm? form, AppDbContext db, CancellationToken cancel)
    {
        form ??= new CreateAssetForm();
        var (values, errors) = AssetInput.Check(form.Name, form.CategoryId, form.Status, form.Lat, form.Lng, form.Notes);
        if (values is null) return Problems.FieldErrors(StatusCodes.Status400BadRequest, errors);
        if (!await CategoryExistsAsync(db, values.CategoryId, cancel)) return UnknownCategory;
        if (!await InsideKsaAsync(db, values.Location, cancel)) return OutsideKsa;

        var asset = new Asset
        {
            AssetNumber = null!, // generated by the database default from asset_number_seq (R-01)
            Name = values.Name,
            CategoryId = values.CategoryId,
            Status = values.Status,
            Location = GeoPointMapper.ToPoint(values.Location),
            Notes = values.Notes,
            SearchText = "",
            IsArchived = false,
        };
        await using var transaction = await db.Database.BeginTransactionAsync(cancel);
        db.Assets.Add(asset);
        try
        {
            await db.SaveChangesAsync(cancel);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
                                              {
                                                  SqlState: PostgresErrorCodes.ForeignKeyViolation,
                                              })
        {
            return UnknownCategory;
        }

        // The number arrives from the database on insert; search_text needs it, so the same row is updated once.
        // registered_at and updated_at are both the database's now() of this transaction (server time).
        await db.Entry(asset).ReloadAsync(cancel);
        asset.SearchText = AssetInput.SearchText(asset.Name, asset.AssetNumber);
        await db.SaveChangesAsync(cancel);
        await transaction.CommitAsync(cancel);

        var created = await ResponseByIdAsync(db, asset.Id, cancel);
        return Results.Created($"/api/assets/{asset.Id}", created);
    }

    private static async Task<IResult> UpdateAsync(
        long id, [FromForm] UpdateAssetForm? form, AppDbContext db, CancellationToken cancel)
    {
        form ??= new UpdateAssetForm();
        var (values, errors) = AssetInput.Check(form.Name, form.CategoryId, form.Status, form.Lat, form.Lng, form.Notes);
        if (form.Version is null) errors["version"] = [ErrorCodes.InvalidValue];
        if (values is null || errors.Count > 0) return Problems.FieldErrors(StatusCodes.Status400BadRequest, errors);
        if (!await CategoryExistsAsync(db, values.CategoryId, cancel)) return UnknownCategory;
        if (!await InsideKsaAsync(db, values.Location, cancel)) return OutsideKsa;

        await using var transaction = await db.Database.BeginTransactionAsync(cancel);
        var asset = await db.Assets.SingleOrDefaultAsync(a => a.Id == id && !a.IsArchived, cancel);
        if (asset is null) return AssetNotFound;

        db.Entry(asset).Property(a => a.Version).OriginalValue = form.Version!.Value;
        asset.Name = values.Name;
        asset.CategoryId = values.CategoryId;
        asset.Status = values.Status;
        asset.Location = GeoPointMapper.ToPoint(values.Location);
        asset.Notes = values.Notes;
        asset.SearchText = AssetInput.SearchText(values.Name, asset.AssetNumber);
        asset.UpdatedAt = await db.Database.SqlQueryRaw<DateTime>("SELECT now() AS \"Value\"").SingleAsync(cancel);
        try
        {
            await db.SaveChangesAsync(cancel);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict;
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
                                              {
                                                  SqlState: PostgresErrorCodes.ForeignKeyViolation,
                                              })
        {
            return UnknownCategory;
        }

        await transaction.CommitAsync(cancel);
        var updated = await ResponseByIdAsync(db, id, cancel);
        return updated is null ? AssetNotFound : Results.Ok(updated);
    }

    private static Task<bool> CategoryExistsAsync(AppDbContext db, int categoryId, CancellationToken cancel) =>
        db.Categories.AnyAsync(c => c.Id == categoryId, cancel);

    /// <summary>Inside check of FR-22 / ADR-008: <c>ST_Covers</c> of a boundary piece on the point, no tolerance.</summary>
    private static Task<bool> InsideKsaAsync(AppDbContext db, GeoPoint location, CancellationToken cancel)
    {
        var point = GeoPointMapper.ToPoint(location);
        return db.KsaBoundaries.AnyAsync(b => b.Geom.Covers(point), cancel);
    }

    private static async Task<AssetResponse?> ResponseByIdAsync(AppDbContext db, long id, CancellationToken cancel)
    {
        var asset = await db.Assets.AsNoTracking().Include(a => a.Category)
            .SingleOrDefaultAsync(a => a.Id == id && !a.IsArchived, cancel);
        return asset is null ? null : ToResponse(asset);
    }

    private static AssetResponse ToResponse(Asset asset)
    {
        var point = GeoPointMapper.ToGeoPoint(asset.Location);
        return new AssetResponse(
            asset.Id, asset.AssetNumber, asset.Name,
            new CategoryRef(asset.Category!.Id, asset.Category.NameAr, asset.Category.NameEn),
            asset.Status, Math.Round(point.Latitude, 7), Math.Round(point.Longitude, 7), asset.Notes,
            asset.RegisteredAt, asset.UpdatedAt, asset.PhotoPath != null, asset.Version);
    }

    /// <summary>Unknown or archived asset → 404 with <c>INVALID_VALUE</c> (api-contract `/assets/{id}`).</summary>
    private static readonly IResult AssetNotFound = Problems.Result(StatusCodes.Status404NotFound, ErrorCodes.InvalidValue);

    private static readonly IResult UnknownCategory = Problems.FieldErrors(StatusCodes.Status400BadRequest,
        new Dictionary<string, string[]> { ["categoryId"] = [ErrorCodes.InvalidValue] });

    private static readonly IResult OutsideKsa = Problems.Result(StatusCodes.Status422UnprocessableEntity, ErrorCodes.OutsideKsa);

    private static readonly IResult Conflict = Problems.Result(StatusCodes.Status409Conflict, ErrorCodes.Conflict);
}
