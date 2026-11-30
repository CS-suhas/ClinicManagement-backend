using ClinicManagement.Application.Common;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Interfaces;

namespace ClinicManagement.Application.Authorization;

public sealed class ClinicAccessPolicy(ICurrentUser currentUser) : IClinicAccessPolicy
{
    public async Task<bool> CanSeeUnverifiedProvidersAsync(Guid clinicId) =>
        currentUser.IsAdministrator() || await currentUser.IsClinicAdminOfAsync(clinicId);

    public Task EnsureCanReadAppointmentsAsync(Guid clinicId) => RequireClinicAdminOrAdministratorAsync(clinicId);

    public Task EnsureCanManageProvidersAsync(Guid clinicId) => RequireClinicAdminOrAdministratorAsync(clinicId);

    private async Task RequireClinicAdminOrAdministratorAsync(Guid clinicId)
    {
        currentUser.RequireAuthenticated();
        if (currentUser.IsAdministrator())
            return;

        if (!await currentUser.IsClinicAdminOfAsync(clinicId))
            throw new ForbiddenException($"The signed-in user does not administer clinic '{clinicId}'.");
    }
}
