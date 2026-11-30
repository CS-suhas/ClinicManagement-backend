using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Repositories;

/// <summary>Reads appointment entities.</summary>
public interface IAppointmentReader
{
    Task<Appointment?> GetAppointmentByIdAsync(Guid appointmentId);
    Task<IEnumerable<Appointment>> GetAllAppointmentsAsync();
    Task<IEnumerable<Appointment>> GetAppointmentsByProviderIdAsync(Guid providerId);
    Task<IEnumerable<Appointment>> GetAppointmentsByPatientIdAsync(Guid patientId);
    Task<IEnumerable<Appointment>> GetAppointmentsByClinicIdAsync(Guid clinicId);
}
