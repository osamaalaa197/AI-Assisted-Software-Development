namespace GeoAssets.Api.Shared;

/// <summary>
/// Riyadh calendar days for the registration-date filter (api-contract v1.4, FR-33; task-specs T-12): Asia/Riyadh
/// is UTC+3 with no daylight saving, so day <c>d</c> is <c>[d 00:00 +03:00, d+1 00:00 +03:00)</c> in UTC.
/// </summary>
public static class RiyadhCalendar
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(3);

    /// <summary>Start of the Riyadh day in UTC; clamped at <see cref="DateTime.MinValue"/> for 0001-01-01.</summary>
    public static DateTime DayStartUtc(DateOnly day) =>
        day == DateOnly.MinValue
            ? DateTime.MinValue
            : new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), Offset).UtcDateTime;

    /// <summary>Exclusive end of the Riyadh day in UTC; null for 9999-12-31 (no representable next day).</summary>
    public static DateTime? NextDayStartUtc(DateOnly day) =>
        day == DateOnly.MaxValue ? null : DayStartUtc(day.AddDays(1));
}
