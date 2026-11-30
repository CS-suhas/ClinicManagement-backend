using ClinicManagement.Application.Common;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Domain.Entities;

namespace ClinicManagement.Application.Tests;

public class CurrentUserGuardTests
{
    [Fact]
    public void RequireAuthenticated_RejectsAnonymousUser()
    {
        var anonymous = new TestCurrentUser { IsAuthenticated = false, Subject = null };

        Assert.Throws<UnauthorizedAccessException>(() => CurrentUserGuard.RequireAuthenticated(anonymous));
    }

    [Fact]
    public void RequireAuthenticated_RejectsUserWithoutSubject()
    {
        var noSubject = new TestCurrentUser { Subject = " " };

        Assert.Throws<UnauthorizedAccessException>(() => CurrentUserGuard.RequireAuthenticated(noSubject));
    }

    [Fact]
    public void RequireSubject_ReturnsSubjectOfSignedInUser()
    {
        var subject = CurrentUserGuard.RequireSubject(new TestCurrentUser { Subject = "kc-1" });

        Assert.Equal("kc-1", subject);
    }

    [Fact]
    public void IsAdministrator_IsTrueOnlyForAdminRole()
    {
        Assert.True(CurrentUserGuard.IsAdministrator(new TestCurrentUser { Roles = ["admin"] }));
        Assert.False(CurrentUserGuard.IsAdministrator(new TestCurrentUser { Roles = ["clinicadmin"] }));
    }

    [Fact]
    public async Task RequireProviderAsync_ForbidsUserWithoutProviderProfile()
    {
        await Assert.ThrowsAsync<ForbiddenException>(
            () => CurrentUserGuard.RequireProviderAsync(new TestCurrentUser(), Guid.NewGuid()));
    }

    [Fact]
    public async Task RequireProviderAsync_ForbidsProviderOtherThanRequested()
    {
        var self = Provider.Create(Guid.NewGuid(), Guid.NewGuid(), "Grace", "Hopper", "Computing");

        await Assert.ThrowsAsync<ForbiddenException>(
            () => CurrentUserGuard.RequireProviderAsync(new TestCurrentUser { Provider = self }, Guid.NewGuid()));
    }

    [Fact]
    public async Task RequireVerifiedProviderAsync_ForbidsUnverifiedProvider()
    {
        var pending = Provider.Register(Guid.NewGuid(), Guid.NewGuid(), "Grace", "Hopper", "Computing");

        await Assert.ThrowsAsync<ForbiddenException>(
            () => CurrentUserGuard.RequireVerifiedProviderAsync(new TestCurrentUser { Provider = pending }, pending.Id));
    }

    [Fact]
    public async Task RequireVerifiedProviderAsync_AllowsVerifiedSelf()
    {
        var verified = Provider.Register(Guid.NewGuid(), Guid.NewGuid(), "Grace", "Hopper", "Computing");
        verified.Verify();

        var result = await CurrentUserGuard.RequireVerifiedProviderAsync(
            new TestCurrentUser { Provider = verified },
            verified.Id);

        Assert.Same(verified, result);
    }

    [Fact]
    public async Task RequirePatientAsync_ForbidsUserWithoutPatientProfile()
    {
        await Assert.ThrowsAsync<ForbiddenException>(
            () => CurrentUserGuard.RequirePatientAsync(new TestCurrentUser()));
    }
}
