namespace ClinicManagement.Application.Repositories;

/// <summary>Lookups over a provider's active bookings, used for slot availability and overlap checks.</summary>
public interface IAppointmentScheduleLookup
{
    Task<IReadOnlyList<DateTimeOffset>> GetActiveStartTimesInRangeAsync(
        Guid providerId,
        DateTimeOffset start,
        DateTimeOffset end);
    Task<bool> HasProviderAppointmentOverlapAsync(
        Guid providerId,
        DateTimeOffset appointmentStart,
        DateTimeOffset appointmentEnd,
        Guid? excludedAppointmentId);
}
