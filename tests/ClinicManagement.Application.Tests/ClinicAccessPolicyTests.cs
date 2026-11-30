using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Common.Exceptions;
using static ClinicManagement.Application.Tests.PolicyTestData;

namespace ClinicManagement.Application.Tests;

public class ClinicAccessPolicyTests
{
    [Fact]
    public async Task CanSeeUnverifiedProvidersAsync_IsTrueForAdministratorAndOwnClinicAdmin()
    {
        var clinicId = Guid.NewGuid();

        Assert.True(await new ClinicAccessPolicy(Administrator()).CanSeeUnverifiedProvidersAsync(clinicId));
        Assert.True(await new ClinicAccessPolicy(new TestCurrentUser { AdministeredClinicIds = [clinicId] })
            .CanSeeUnverifiedProvidersAsync(clinicId));
    }

    [Fact]
    public async Task CanSeeUnverifiedProvidersAsync_IsFalseForOtherCallers()
    {
        var clinicId = Guid.NewGuid();

        Assert.False(await new ClinicAccessPolicy(Anonymous()).CanSeeUnverifiedProvidersAsync(clinicId));
        Assert.False(await new ClinicAccessPolicy(new TestCurrentUser { Provider = NewProvider(clinicId) })
            .CanSeeUnverifiedProvidersAsync(clinicId));
        Assert.False(await new ClinicAccessPolicy(new TestCurrentUser { AdministeredClinicIds = [Guid.NewGuid()] })
            .CanSeeUnverifiedProvidersAsync(clinicId));
    }

    [Fact]
    public async Task EnsureCanReadAppointmentsAsync_AllowsAdministratorWithoutClinicAssignment()
    {
        await new ClinicAccessPolicy(Administrator()).EnsureCanReadAppointmentsAsync(Guid.NewGuid());
    }

    [Fact]
    public async Task EnsureCanReadAppointmentsAsync_AllowsAdminOfThatClinic()
    {
        var clinicId = Guid.NewGuid();

        await new ClinicAccessPolicy(new TestCurrentUser { AdministeredClinicIds = [clinicId] })
            .EnsureCanReadAppointmentsAsync(clinicId);
    }

    [Fact]
    public async Task EnsureCanReadAppointmentsAsync_ForbidsClinicAdminOfAnotherClinic()
    {
        var clinicId = Guid.NewGuid();
        var caller = new TestCurrentUser { Roles = ["clinicadmin"], AdministeredClinicIds = [Guid.NewGuid()] };

        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => new ClinicAccessPolicy(caller).EnsureCanReadAppointmentsAsync(clinicId));

        Assert.Equal($"The signed-in user does not administer clinic '{clinicId}'.", exception.Message);
    }

    [Fact]
    public async Task EnsureCanReadAppointmentsAsync_RejectsAnonymousUser()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => new ClinicAccessPolicy(Anonymous()).EnsureCanReadAppointmentsAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task EnsureCanManageProvidersAsync_AllowsAdministratorAndOwnClinicAdminOnly()
    {
        var clinicId = Guid.NewGuid();

        await new ClinicAccessPolicy(Administrator()).EnsureCanManageProvidersAsync(clinicId);
        await new ClinicAccessPolicy(new TestCurrentUser { AdministeredClinicIds = [clinicId] })
            .EnsureCanManageProvidersAsync(clinicId);
        await Assert.ThrowsAsync<ForbiddenException>(
            () => new ClinicAccessPolicy(new TestCurrentUser { Provider = NewProvider(clinicId) })
                .EnsureCanManageProvidersAsync(clinicId));
    }
}
