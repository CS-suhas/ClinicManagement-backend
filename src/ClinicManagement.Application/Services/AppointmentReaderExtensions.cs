using ClinicManagement.Application.Common;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Services;

internal static class AppointmentReaderExtensions
{
    /// <summary>Validates the id and loads the appointment, or throws 404 when it does not exist.</summary>
    public static async Task<Appointment> GetRequiredAppointmentAsync(
        this IAppointmentReader appointmentReader,
        Guid appointmentId)
    {
        RequestValidator.EnsureGuid(appointmentId, nameof(appointmentId), "Appointment ID");

        return await appointmentReader.GetAppointmentByIdAsync(appointmentId)
            ?? throw new ResourceNotFoundException("Appointment", appointmentId);
    }
}
