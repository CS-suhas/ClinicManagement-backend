using ClinicManagement.Application.Common;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Models;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.Authorization;

public sealed class ProviderAccessPolicy(ICurrentUser currentUser, IClinicAccessPolicy clinicAccessPolicy)
    : IProviderAccessPolicy
{
    public async Task EnsureCanViewAppointmentsAsync(Provider provider)
    {
        currentUser.RequireAuthenticated();
        if (currentUser.IsAdministrator())
            return;
        if (await currentUser.GetProviderAsync() is { } self && self.Id == provider.Id)
            return;
        if (await currentUser.IsClinicAdminOfAsync(provider.ClinicId))
            return;

        throw new ForbiddenException($"Provider '{provider.Id}' appointments are not visible to the signed-in user.");
    }

    public async Task EnsureCanUpdateAsync(ProviderRequest request)
    {
        if (currentUser.IsAdministrator())
            return;

        var self = await currentUser.RequireProviderAsync(request.Id);
        if (self.ClinicId != request.ClinicId)
            throw new ForbiddenException("Providers cannot change their own clinic.");
    }

    public Task EnsureCanChangeVerificationAsync(Provider provider) =>
        clinicAccessPolicy.EnsureCanManageProvidersAsync(provider.ClinicId);

    public Task EnsureCanViewCalendarAsync(Guid providerId) => currentUser.RequireVerifiedProviderAsync(providerId);

    public bool CanSeeUnverifiedProviders() => currentUser.IsAdministrator();

    public ProviderVerificationStatus? ResolveVerificationFilter(ProviderVerificationStatus? requested) =>
        CanSeeUnverifiedProviders() ? requested : ProviderVerificationStatus.VERIFIED;
}
