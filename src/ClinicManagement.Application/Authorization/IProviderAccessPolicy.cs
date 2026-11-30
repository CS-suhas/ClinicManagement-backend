using ClinicManagement.Application.Models;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.Authorization;

/// <summary>Decides who may see and manage providers, their appointments and their verification.</summary>
public interface IProviderAccessPolicy
{
    /// <summary>Administrators, the provider themself and the administrators of the provider's clinic may see the provider's appointments and patient roster.</summary>
    Task EnsureCanViewAppointmentsAsync(Provider provider);

    /// <summary>Administrators may update any provider; a provider may update their own profile but not move to another clinic.</summary>
    Task EnsureCanUpdateAsync(ProviderRequest request);

    /// <summary>Only administrators and the administrators of the provider's clinic may verify or reject the provider.</summary>
    Task EnsureCanChangeVerificationAsync(Provider provider);

    /// <summary>Only the verified provider themself may read their calendar.</summary>
    Task EnsureCanViewCalendarAsync(Guid providerId);

    /// <summary>Only administrators see providers that are not verified in platform-wide listings and searches.</summary>
    bool CanSeeUnverifiedProviders();

    /// <summary>Returns the verification-status filter the signed-in user may apply to a provider listing.</summary>
    ProviderVerificationStatus? ResolveVerificationFilter(ProviderVerificationStatus? requested);
}
