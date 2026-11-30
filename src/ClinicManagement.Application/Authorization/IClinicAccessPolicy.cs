namespace ClinicManagement.Application.Authorization;

/// <summary>Decides who may see a clinic's internal data and manage its providers.</summary>
public interface IClinicAccessPolicy
{
    /// <summary>Administrators and the clinic's administrators also see providers that are not verified yet.</summary>
    Task<bool> CanSeeUnverifiedProvidersAsync(Guid clinicId);

    /// <summary>Only administrators and the clinic's administrators may read the clinic's appointments.</summary>
    Task EnsureCanReadAppointmentsAsync(Guid clinicId);

    /// <summary>Only administrators and the clinic's administrators may verify or reject the clinic's providers.</summary>
    Task EnsureCanManageProvidersAsync(Guid clinicId);
}
