using ClinicManagement.Application.Common.Settings;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Exceptions;

namespace ClinicManagement.Application.Scheduling;

public sealed class AppointmentSchedulingPolicy(
    ClinicManagementSettings clinicSettings,
    IAppointmentRepository appointmentRepository) : IAppointmentSchedulingPolicy
{
    public void EnsureWithinClinicHours(DateTimeOffset appointmentDateTime)
    {
        var appointmentEnd = appointmentDateTime.AddMinutes(clinicSettings.DefaultAppointmentDurationMinutes);
        var appointmentStartTime = TimeOnly.FromDateTime(appointmentDateTime.DateTime);
        var appointmentEndTime = TimeOnly.FromDateTime(appointmentEnd.DateTime);

        if (appointmentStartTime < clinicSettings.DefaultClinicStartTime
            || appointmentEnd.Date != appointmentDateTime.Date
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
        var hasOverlap = await appointmentRepository.HasProviderAppointmentOverlapAsync(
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
