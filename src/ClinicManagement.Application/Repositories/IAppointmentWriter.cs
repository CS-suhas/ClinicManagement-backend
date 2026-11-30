using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.Repositories;

/// <summary>Creates, updates and deletes appointments, including status transitions.</summary>
public interface IAppointmentWriter
{
    Task<Guid> AddAppointmentAsync(Appointment request, Guid patientId, Guid providerId);
    Task<Guid> UpdateAppointmentAsync(Appointment request, Guid patientId, Guid providerId);
    Task<Guid> DeleteAppointmentAsync(Guid appointmentId);
    Task<bool> TryUpdateStatusAsync(Guid appointmentId, AppointmentStatus expected, AppointmentStatus next);
}
