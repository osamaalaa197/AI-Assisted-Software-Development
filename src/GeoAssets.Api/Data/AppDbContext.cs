using GeoAssets.Api.Shared.Domain;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Data;

/// <summary>
/// The one EF Core context (ADR-004, ADR-013): tables, types and indexes exactly as data-model v1.4.
/// Database-specific mapping (citext, xmin, sequence, GiST/GIN indexes) stays in this file.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<LoginFailure> LoginFailures => Set<LoginFailure>();
    public DbSet<BoundarySource> BoundarySources => Set<BoundarySource>();
    public DbSet<KsaBoundary> KsaBoundaries => Set<KsaBoundary>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    /// <summary>Applies the shared options: Npgsql with NetTopologySuite and snake_case names.</summary>
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString, npgsql => npgsql.UseNetTopologySuite())
            .UseSnakeCaseNamingConvention();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasPostgresExtension("postgis");
        model.HasPostgresExtension("pg_trgm");
        model.HasPostgresExtension("citext");

        // MAXVALUE 999999 so the sequence fails loudly instead of lpad truncating (data-model §assets).
        model.HasSequence<long>("asset_number_seq").StartsAt(1).IncrementsBy(1).HasMax(999999);

        model.Entity<User>(user =>
        {
            user.ToTable("users", t => t.HasCheckConstraint("ck_users_role", "role IN ('ADMIN','VIEWER')"));
            user.Property(u => u.Id).UseIdentityAlwaysColumn();
            user.Property(u => u.Username).HasColumnType("citext");
            user.Property(u => u.IsActive).HasDefaultValue(true);
            user.Property(u => u.CreatedAt).HasDefaultValueSql("now()");
            user.HasIndex(u => u.Username).IsUnique();
        });

        model.Entity<Category>(category =>
        {
            category.Property(c => c.Id).UseIdentityAlwaysColumn();
            category.Property(c => c.NameEn).HasColumnType("citext");
            category.Property(c => c.CreatedAt).HasDefaultValueSql("now()");
            category.HasIndex(c => c.NameArNorm).IsUnique();
            category.HasIndex(c => c.NameEn).IsUnique();
        });

        model.Entity<Asset>(asset =>
        {
            asset.ToTable("assets", t => t.HasCheckConstraint("ck_assets_status",
                "status IN ('GOOD','NEEDS_MAINTENANCE','OUT_OF_SERVICE')"));
            asset.Property(a => a.Id).UseIdentityAlwaysColumn();
            asset.Property(a => a.AssetNumber)
                .HasDefaultValueSql("'AST-' || lpad(nextval('asset_number_seq')::text, 6, '0')")
                .ValueGeneratedOnAdd();
            asset.Property(a => a.AssetNumber).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Throw);
            asset.Property(a => a.Location).HasColumnType("geography(Point,4326)");
            asset.Property(a => a.RegisteredAt).HasDefaultValueSql("now()");
            asset.Property(a => a.UpdatedAt).HasDefaultValueSql("now()");
            asset.Property(a => a.IsArchived).HasDefaultValue(false);
            asset.Property(a => a.Version).IsRowVersion(); // xmin (TC-082)
            asset.HasOne(a => a.Category).WithMany().HasForeignKey(a => a.CategoryId).OnDelete(DeleteBehavior.Restrict);

            asset.HasIndex(a => a.AssetNumber).IsUnique();
            // Partial indexes: queries state NOT is_archived literally so these are used (RV-GIS-09).
            asset.HasIndex(a => a.Location).HasMethod("gist").HasFilter("NOT is_archived");
            asset.HasIndex(a => a.SearchText).HasMethod("gin").HasOperators("gin_trgm_ops").HasFilter("NOT is_archived");
            asset.HasIndex(a => new { a.RegisteredAt, a.Id }).IsDescending(true, true).HasFilter("NOT is_archived");
            asset.HasIndex(a => new { a.CategoryId, a.Status }).HasFilter("NOT is_archived");
        });

        model.Entity<UserSession>(session =>
        {
            session.Property(s => s.Id).ValueGeneratedNever();
            session.HasOne<User>().WithMany().HasForeignKey(s => s.UserId);
            session.HasIndex(s => s.UserId).HasFilter("revoked_at IS NULL");
        });

        model.Entity<LoginFailure>(failure =>
        {
            failure.Property(f => f.Id).UseIdentityAlwaysColumn();
            failure.Property(f => f.UsernameNorm).HasColumnType("citext");
            failure.Property(f => f.ClientIp).HasColumnType("inet");
            failure.Property(f => f.FailedAt).HasDefaultValueSql("now()");
            failure.HasIndex(f => new { f.UsernameNorm, f.ClientIp, f.FailedAt });
        });

        model.Entity<BoundarySource>(source =>
        {
            source.ToTable("boundary_source");
            source.Property(s => s.Id).ValueGeneratedNever();
        });

        model.Entity<KsaBoundary>(boundary =>
        {
            boundary.ToTable("ksa_boundary");
            boundary.Property(b => b.Id).UseIdentityAlwaysColumn();
            boundary.Property(b => b.Geom).HasColumnType("geometry(MultiPolygon,4326)");
            boundary.HasIndex(b => b.Geom).HasMethod("gist");
        });
    }
}
