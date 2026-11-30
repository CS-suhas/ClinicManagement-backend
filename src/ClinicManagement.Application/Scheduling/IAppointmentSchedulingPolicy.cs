namespace ClinicManagement.Application.Scheduling;

/// <summary>Decides when an appointment may be scheduled.</summary>
public interface IAppointmentSchedulingPolicy
{
    /// <summary>The appointment must start at or after clinic opening and end by closing on the same day.</summary>
    void EnsureWithinClinicHours(DateTimeOffset appointmentDateTime);

    /// <summary>The provider must have no other appointment within one appointment duration of the requested time.</summary>
    Task EnsureNoProviderOverlapAsync(
        Guid providerId,
        DateTimeOffset requestedAppointmentDateTime,
        Guid? excludedAppointmentId);
}
