using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Api.Shared.Rules;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Data;

/// <summary>
/// First-start seed (data-model §Migrations &amp; seed, task-specs T-02): the three categories of FR-19 and the first
/// administrator from GEOASSETS_ADMIN_USERNAME / GEOASSETS_ADMIN_PASSWORD (FR-03, ADR-007 RV-SEC-11, T-02 Q3).
/// </summary>
public static class Seed
{
    /// <summary>FR-19, Arabic + English as in the SRS; <c>name_ar_norm</c> = <c>ArabicText.Normalise(name_ar)</c> (T-06 Q8).</summary>
    public static readonly (string Ar, string En)[] Categories =
    [
        ("أعمدة الإنارة", "Street lights"),
        ("الأشجار", "Trees"),
        ("اللوحات الإرشادية", "Signboards"),
    ];

    public static async Task CategoriesAsync(AppDbContext db, CancellationToken cancel)
    {
        if (await db.Categories.AnyAsync(cancel)) return; // only on a fresh installation
        db.Categories.AddRange(Categories.Select(c => new Category { NameAr = c.Ar, NameArNorm = ArabicText.Normalise(c.Ar), NameEn = c.En }));
        await db.SaveChangesAsync(cancel);
    }

    /// <summary>Creates the first admin when no admin exists; refuses to start when the variables are missing or invalid.</summary>
    public static async Task FirstAdminAsync(AppDbContext db, IConfiguration configuration, CancellationToken cancel)
    {
        if (await db.Users.AnyAsync(u => u.Role == UserRoles.Admin, cancel)) return;

        var username = configuration["GEOASSETS_ADMIN_USERNAME"]?.Trim();
        var password = configuration["GEOASSETS_ADMIN_PASSWORD"];
        var problems = new List<string>();
        if (!UsernameRule.IsValid(username))
        {
            problems.Add($"GEOASSETS_ADMIN_USERNAME is missing or invalid ({UsernameRule.MinLength}–{UsernameRule.MaxLength} " +
                         "characters: letters, digits, '.', '_', '-'; no spaces).");
        }
        if (!PasswordRule.IsValid(password))
        {
            problems.Add($"GEOASSETS_ADMIN_PASSWORD is missing or shorter than {PasswordRule.MinLength} characters.");
        }
        if (problems.Count > 0)
        {
            throw new InvalidOperationException(
                "GeoAssets cannot start: no administrator exists yet." + Environment.NewLine + "- " +
                string.Join(Environment.NewLine + "- ", problems) + Environment.NewLine +
                "Set them in .env (see .env.example), then start again.");
        }

        var admin = new User { FullName = username!, Username = username!, Role = UserRoles.Admin, IsActive = true };
        admin.PasswordHash = new PasswordHasher<User>().HashPassword(admin, password!);
        db.Users.Add(admin);
        await db.SaveChangesAsync(cancel);
    }
}
