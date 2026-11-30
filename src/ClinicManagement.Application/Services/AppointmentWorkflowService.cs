using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Exceptions;

namespace ClinicManagement.Application.Services;

public class AppointmentWorkflowService(
    IAppointmentReader appointmentReader,
    IAppointmentWriter appointmentWriter,
    IAppointmentAccessPolicy accessPolicy,
    TimeProvider timeProvider) : IAppointmentWorkflowService
{
    public Task ConfirmAppointmentAsync(Guid appointmentId) =>
        ChangeProviderStatusAsync(appointmentId, (appointment, now) => appointment.Confirm(now));

    public Task DeclineAppointmentAsync(Guid appointmentId) =>
        ChangeProviderStatusAsync(appointmentId, (appointment, now) => appointment.Decline(now));

    public async Task CancelAppointmentAsync(Guid appointmentId)
    {
        var appointment = await appointmentReader.GetRequiredAppointmentAsync(appointmentId);
        await accessPolicy.EnsureCanCancelAsync(appointment);
        await ApplyStatusChangeAsync(appointment, (item, now) => item.Cancel(now));
    }

    public Task CompleteAppointmentAsync(Guid appointmentId) =>
        ChangeProviderStatusAsync(appointmentId, (appointment, now) => appointment.Complete(now));

    private async Task ChangeProviderStatusAsync(Guid appointmentId, Action<Appointment, DateTimeOffset> transition)
    {
        var appointment = await appointmentReader.GetRequiredAppointmentAsync(appointmentId);
        await accessPolicy.EnsureCanRespondAsync(appointment);
        await ApplyStatusChangeAsync(appointment, transition);
    }

    private async Task ApplyStatusChangeAsync(Appointment appointment, Action<Appointment, DateTimeOffset> transition)
    {
        var expected = appointment.Status;
        transition(appointment, timeProvider.GetUtcNow());

        if (!await appointmentWriter.TryUpdateStatusAsync(appointment.Id, expected, appointment.Status))
            throw new ConcurrentModificationException("Appointment", appointment.Id);
    }
}
