using ClinicManagement.Application.Models;
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Authorization;

/// <summary>Decides who may book, see, search and act on appointments.</summary>
public interface IAppointmentAccessPolicy
{
    /// <summary>Returns the signed-in patient, who is the only party allowed to book an appointment.</summary>
    Task<Patient> RequireBookingPatientAsync();

    /// <summary>Narrows a search to the appointments the signed-in user may see.</summary>
    Task<AppointmentSearchQuery> ScopeSearchAsync(AppointmentSearchQuery query);

    /// <summary>Administrators, participants and administrators of the appointment's clinic may view it.</summary>
    Task EnsureCanViewAsync(Appointment appointment);

    /// <summary>Only the appointment's patient or provider may cancel it.</summary>
    Task EnsureCanCancelAsync(Appointment appointment);

    /// <summary>Only the appointment's own verified provider may confirm, decline or complete it.</summary>
    Task EnsureCanRespondAsync(Appointment appointment);
}
