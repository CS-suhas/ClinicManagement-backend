namespace ClinicManagement.Application.Common.Settings;

public sealed class ClinicManagementSettings
{
    public const string SectionName = "ClinicManagementSettings";

    private TimeZoneInfo? timeZone;

    public int DefaultAppointmentDurationMinutes { get; init; } = 20;
    public TimeOnly DefaultClinicStartTime { get; init; } = new(8, 0);
    public TimeOnly DefaultClinicEndTime { get; init; } = new(16, 0);

    /// <summary>IANA time zone the clinic hours and calendar days are in, e.g. "Asia/Colombo".</summary>
    public string ClinicTimeZone { get; init; } = "UTC";

    public TimeZoneInfo TimeZone => timeZone ??= TimeZoneInfo.FindSystemTimeZoneById(ClinicTimeZone);
}
