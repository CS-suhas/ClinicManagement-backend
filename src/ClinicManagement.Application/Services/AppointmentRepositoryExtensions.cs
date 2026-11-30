using ClinicManagement.Application.Common;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Services;

internal static class AppointmentRepositoryExtensions
{
    /// <summary>Validates the id and loads the appointment, or throws 404 when it does not exist.</summary>
    public static async Task<Appointment> GetRequiredAppointmentAsync(
        this IAppointmentRepository appointmentRepository,
        Guid appointmentId)
    {
        RequestValidator.EnsureGuid(appointmentId, nameof(appointmentId), "Appointment ID");

        return await appointmentRepository.GetAppointmentByIdAsync(appointmentId)
            ?? throw new ResourceNotFoundException("Appointment", appointmentId);
    }
}
