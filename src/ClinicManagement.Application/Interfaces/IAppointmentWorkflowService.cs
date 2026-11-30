namespace ClinicManagement.Application.Interfaces;

/// <summary>Moves appointments through their status lifecycle.</summary>
public interface IAppointmentWorkflowService
{
    Task ConfirmAppointmentAsync(Guid appointmentId);
    Task DeclineAppointmentAsync(Guid appointmentId);
    Task CancelAppointmentAsync(Guid appointmentId);
    Task CompleteAppointmentAsync(Guid appointmentId);
}
