using ClinicManagement.Application.Common;
using ClinicManagement.Application.Common.Settings;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Exceptions;

namespace ClinicManagement.Application.Scheduling;

public sealed class AppointmentSchedulingPolicy(
    ClinicManagementSettings clinicSettings,
    IAppointmentScheduleLookup scheduleLookup) : IAppointmentSchedulingPolicy
{
    public void EnsureWithinClinicHours(DateTimeOffset appointmentDateTime)
    {
        var zone = clinicSettings.TimeZone;
        var localStart = zone.ToLocal(appointmentDateTime);
        var localEnd = zone.ToLocal(appointmentDateTime.AddMinutes(clinicSettings.DefaultAppointmentDurationMinutes));
        var appointmentStartTime = TimeOnly.FromDateTime(localStart.DateTime);
        var appointmentEndTime = TimeOnly.FromDateTime(localEnd.DateTime);

        if (appointmentStartTime < clinicSettings.DefaultClinicStartTime
            || localEnd.Date != localStart.Date
            || appointmentEndTime > clinicSettings.DefaultClinicEndTime)
        {
            throw new AppointmentOutsideClinicHoursException(
                clinicSettings.DefaultClinicStartTime,
                clinicSettings.DefaultClinicEndTime);
        }
    }

    public async Task EnsureNoProviderOverlapAsync(
        Guid providerId,
        DateTimeOffset requestedAppointmentDateTime,
        Guid? excludedAppointmentId)
    {
        var duration = TimeSpan.FromMinutes(clinicSettings.DefaultAppointmentDurationMinutes);
        var hasOverlap = await scheduleLookup.HasProviderAppointmentOverlapAsync(
            providerId,
            requestedAppointmentDateTime - duration,
            requestedAppointmentDateTime + duration,
            excludedAppointmentId);
        if (hasOverlap)
        {
            throw new ProviderAppointmentOverlapException(providerId);
        }
    }
}
