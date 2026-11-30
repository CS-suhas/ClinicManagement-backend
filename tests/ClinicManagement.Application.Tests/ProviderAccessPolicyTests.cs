using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Models;
using ClinicManagement.Domain.Enums;
using static ClinicManagement.Application.Tests.PolicyTestData;

namespace ClinicManagement.Application.Tests;

public class ProviderAccessPolicyTests
{
    private static ProviderAccessPolicy PolicyFor(TestCurrentUser currentUser) =>
        new(currentUser, new ClinicAccessPolicy(currentUser));

    private static ProviderRequest UpdateRequest(Guid providerId, Guid clinicId) =>
        new(providerId, clinicId, "Grace", "Hopper", "Computing");

    [Fact]
    public async Task EnsureCanViewAppointmentsAsync_AllowsAdministratorSelfAndOwnClinicAdmin()
    {
        var provider = NewProvider();

        await PolicyFor(Administrator()).EnsureCanViewAppointmentsAsync(provider);
        await PolicyFor(new TestCurrentUser { Provider = provider }).EnsureCanViewAppointmentsAsync(provider);
        await PolicyFor(new TestCurrentUser { AdministeredClinicIds = [provider.ClinicId] })
            .EnsureCanViewAppointmentsAsync(provider);
    }

    [Fact]
    public async Task EnsureCanViewAppointmentsAsync_ForbidsOtherProviderAndPatient()
    {
        var provider = NewProvider();

        await Assert.ThrowsAsync<ForbiddenException>(
            () => PolicyFor(new TestCurrentUser { Provider = NewProvider(provider.ClinicId) })
                .EnsureCanViewAppointmentsAsync(provider));
        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => PolicyFor(new TestCurrentUser { Patient = NewPatient() }).EnsureCanViewAppointmentsAsync(provider));
        Assert.Equal(
            $"Provider '{provider.Id}' appointments are not visible to the signed-in user.",
            exception.Message);
    }

    [Fact]
    public async Task EnsureCanViewAppointmentsAsync_RejectsAnonymousUser()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => PolicyFor(Anonymous()).EnsureCanViewAppointmentsAsync(NewProvider()));
    }

    [Fact]
    public async Task EnsureCanUpdateAsync_AllowsAdministratorToMoveAnyProvider()
    {
        await PolicyFor(Administrator()).EnsureCanUpdateAsync(UpdateRequest(Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public async Task EnsureCanUpdateAsync_AllowsProviderToEditOwnProfileInSameClinic()
    {
        var self = NewProvider();

        await PolicyFor(new TestCurrentUser { Provider = self }).EnsureCanUpdateAsync(UpdateRequest(self.Id, self.ClinicId));
    }

    [Fact]
    public async Task EnsureCanUpdateAsync_ForbidsProviderChangingOwnClinic()
    {
        var self = NewProvider();

        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => PolicyFor(new TestCurrentUser { Provider = self }).EnsureCanUpdateAsync(UpdateRequest(self.Id, Guid.NewGuid())));

        Assert.Equal("Providers cannot change their own clinic.", exception.Message);
    }

    [Fact]
    public async Task EnsureCanUpdateAsync_ForbidsEditingAnotherProvider()
    {
        var other = NewProvider();

        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => PolicyFor(new TestCurrentUser { Provider = NewProvider() })
                .EnsureCanUpdateAsync(UpdateRequest(other.Id, other.ClinicId)));

        Assert.Equal($"Provider '{other.Id}' is not the signed-in provider.", exception.Message);
    }

    [Fact]
    public async Task EnsureCanChangeVerificationAsync_AllowsAdministratorAndOwnClinicAdminOnly()
    {
        var pending = NewPendingProvider();

        await PolicyFor(Administrator()).EnsureCanChangeVerificationAsync(pending);
        await PolicyFor(new TestCurrentUser { AdministeredClinicIds = [pending.ClinicId] })
            .EnsureCanChangeVerificationAsync(pending);
        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => PolicyFor(new TestCurrentUser { AdministeredClinicIds = [Guid.NewGuid()] })
                .EnsureCanChangeVerificationAsync(pending));
        Assert.Equal($"The signed-in user does not administer clinic '{pending.ClinicId}'.", exception.Message);
    }

    [Fact]
    public async Task EnsureCanChangeVerificationAsync_ForbidsTheProviderThemself()
    {
        var pending = NewPendingProvider();

        await Assert.ThrowsAsync<ForbiddenException>(
            () => PolicyFor(new TestCurrentUser { Provider = pending }).EnsureCanChangeVerificationAsync(pending));
    }

    [Fact]
    public async Task EnsureCanViewCalendarAsync_AllowsOnlyVerifiedSelf()
    {
        var verified = NewProvider();
        var pending = NewPendingProvider();

        await PolicyFor(new TestCurrentUser { Provider = verified }).EnsureCanViewCalendarAsync(verified.Id);
        await Assert.ThrowsAsync<ForbiddenException>(
            () => PolicyFor(new TestCurrentUser { Provider = pending }).EnsureCanViewCalendarAsync(pending.Id));
        await Assert.ThrowsAsync<ForbiddenException>(
            () => PolicyFor(new TestCurrentUser { Provider = verified }).EnsureCanViewCalendarAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<ForbiddenException>(
            () => PolicyFor(Administrator()).EnsureCanViewCalendarAsync(verified.Id));
    }

    [Fact]
    public void CanSeeUnverifiedProviders_IsTrueOnlyForAdministrator()
    {
        Assert.True(PolicyFor(Administrator()).CanSeeUnverifiedProviders());
        Assert.False(PolicyFor(new TestCurrentUser { Roles = ["clinicadmin"], AdministeredClinicIds = [Guid.NewGuid()] })
            .CanSeeUnverifiedProviders());
        Assert.False(PolicyFor(Anonymous()).CanSeeUnverifiedProviders());
    }

    [Fact]
    public void ResolveVerificationFilter_HonoursAdministratorChoice()
    {
        var policy = PolicyFor(Administrator());

        Assert.Null(policy.ResolveVerificationFilter(null));
        Assert.Equal(ProviderVerificationStatus.PENDING, policy.ResolveVerificationFilter(ProviderVerificationStatus.PENDING));
    }

    [Fact]
    public void ResolveVerificationFilter_ForcesVerifiedForEveryoneElse()
    {
        var policy = PolicyFor(new TestCurrentUser { AdministeredClinicIds = [Guid.NewGuid()] });

        Assert.Equal(ProviderVerificationStatus.VERIFIED, policy.ResolveVerificationFilter(null));
        Assert.Equal(ProviderVerificationStatus.VERIFIED, policy.ResolveVerificationFilter(ProviderVerificationStatus.REJECTED));
    }
}
