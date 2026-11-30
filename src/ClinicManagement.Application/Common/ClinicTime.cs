namespace ClinicManagement.Application.Common;

/// <summary>Converts between instants and the clinic's local calendar days and wall-clock times.</summary>
public static class ClinicTime
{
    public static DateTimeOffset ToLocal(this TimeZoneInfo zone, DateTimeOffset instant) =>
        TimeZoneInfo.ConvertTime(instant, zone);

    public static DateOnly Today(this TimeZoneInfo zone, DateTimeOffset now) =>
        DateOnly.FromDateTime(zone.ToLocal(now).DateTime);

    public static DateTimeOffset At(this TimeZoneInfo zone, DateOnly day, TimeOnly time)
    {
        var local = day.ToDateTime(time, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }

    public static DateTimeOffset StartOfDay(this TimeZoneInfo zone, DateOnly day) =>
        zone.At(day, TimeOnly.MinValue);
}
