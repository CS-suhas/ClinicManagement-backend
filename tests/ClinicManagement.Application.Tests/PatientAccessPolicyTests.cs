using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Repositories;
using static ClinicManagement.Application.Tests.PolicyTestData;

namespace ClinicManagement.Application.Tests;

public class PatientAccessPolicyTests
{
    [Fact]
    public async Task EnsureCanReadAsync_AllowsAdministratorForAnyPatient()
    {
        await new PatientAccessPolicy(Administrator()).EnsureCanReadAsync(Guid.NewGuid());
    }

    [Fact]
    public async Task EnsureCanReadAsync_AllowsThePatientThemself()
    {
        var patient = NewPatient();

        await new PatientAccessPolicy(new TestCurrentUser { Patient = patient }).EnsureCanReadAsync(patient.Id);
    }

    [Fact]
    public async Task EnsureCanReadAsync_ForbidsAnotherPatient()
    {
        var patientId = Guid.NewGuid();

        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => new PatientAccessPolicy(new TestCurrentUser { Patient = NewPatient() }).EnsureCanReadAsync(patientId));

        Assert.Equal($"Patient '{patientId}' is not the signed-in patient.", exception.Message);
    }

    [Fact]
    public async Task EnsureCanReadAsync_ForbidsUserWithoutPatientProfile()
    {
        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => new PatientAccessPolicy(new TestCurrentUser { Provider = NewProvider() }).EnsureCanReadAsync(Guid.NewGuid()));

        Assert.Equal("The signed-in user is not a registered patient.", exception.Message);
    }

    [Fact]
    public async Task EnsureCanReadAsync_RejectsAnonymousUserAsUnauthorized()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => new PatientAccessPolicy(Anonymous()).EnsureCanReadAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task EnsureCanEditAsync_AllowsOnlyThePatientThemself()
    {
        var patient = NewPatient();

        await new PatientAccessPolicy(new TestCurrentUser { Patient = patient }).EnsureCanEditAsync(patient.Id);
        await Assert.ThrowsAsync<ForbiddenException>(
            () => new PatientAccessPolicy(new TestCurrentUser { Patient = NewPatient() }).EnsureCanEditAsync(patient.Id));
    }

    [Fact]
    public async Task EnsureCanEditAsync_ForbidsAdministratorWithoutPatientProfile()
    {
        await Assert.ThrowsAsync<ForbiddenException>(
            () => new PatientAccessPolicy(Administrator()).EnsureCanEditAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ResolveSummaryScopeAsync_GivesAdministratorAndPatientEveryAppointment()
    {
        var patient = NewPatient();
        var appointment = NewAppointment(patient, NewProvider());

        var adminScope = await new PatientAccessPolicy(Administrator()).ResolveSummaryScopeAsync(patient.Id, []);
        var selfScope = await new PatientAccessPolicy(new TestCurrentUser { Patient = patient })
            .ResolveSummaryScopeAsync(patient.Id, []);

        Assert.Same(PatientSummaryScope.All, adminScope);
        Assert.Same(PatientSummaryScope.All, selfScope);
        Assert.True(adminScope.Includes(appointment));
    }

    [Fact]
    public async Task ResolveSummaryScopeAsync_LimitsClinicAdminToAdministeredClinics()
    {
        var patient = NewPatient();
        var clinicId = Guid.NewGuid();
        var own = NewAppointment(patient, NewProvider(clinicId));
        var other = NewAppointment(patient, NewProvider());

        var scope = await new PatientAccessPolicy(new TestCurrentUser { AdministeredClinicIds = [clinicId] })
            .ResolveSummaryScopeAsync(patient.Id, [own, other]);

        Assert.True(scope.Includes(own));
        Assert.False(scope.Includes(other));
    }

    [Fact]
    public async Task ResolveSummaryScopeAsync_LimitsVerifiedProviderToOwnAppointments()
    {
        var patient = NewPatient();
        var doctor = NewProvider();
        var own = NewAppointment(patient, doctor);
        var other = NewAppointment(patient, NewProvider());

        var scope = await new PatientAccessPolicy(new TestCurrentUser { Provider = doctor })
            .ResolveSummaryScopeAsync(patient.Id, [own, other]);

        Assert.True(scope.Includes(own));
        Assert.False(scope.Includes(other));
    }

    [Fact]
    public async Task ResolveSummaryScopeAsync_ForbidsUnverifiedProviderOfThePatient()
    {
        var patient = NewPatient();
        var pending = NewPendingProvider();

        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => new PatientAccessPolicy(new TestCurrentUser { Provider = pending })
                .ResolveSummaryScopeAsync(patient.Id, [NewAppointment(patient, pending)]));

        Assert.Equal($"Patient '{patient.Id}' summary is not visible to the signed-in user.", exception.Message);
    }

    [Fact]
    public async Task ResolveSummaryScopeAsync_ForbidsClinicAdminAndProviderWithoutSharedAppointments()
    {
        var patient = NewPatient();
        var appointments = new[] { NewAppointment(patient, NewProvider()) };
        var caller = new TestCurrentUser { Provider = NewProvider(), AdministeredClinicIds = [Guid.NewGuid()] };

        await Assert.ThrowsAsync<ForbiddenException>(
            () => new PatientAccessPolicy(caller).ResolveSummaryScopeAsync(patient.Id, appointments));
    }

    [Fact]
    public async Task ResolveSummaryScopeAsync_RejectsAnonymousUser()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => new PatientAccessPolicy(Anonymous()).ResolveSummaryScopeAsync(Guid.NewGuid(), []));
    }

    [Fact]
    public async Task ResolveSearchScopeAsync_GivesAdministratorEveryPatient()
    {
        var scope = await new PatientAccessPolicy(Administrator()).ResolveSearchScopeAsync();

        Assert.Same(PatientSearchScope.All, scope);
    }

    [Fact]
    public async Task ResolveSearchScopeAsync_CombinesVerifiedProviderAndDistinctAdministeredClinics()
    {
        var doctor = NewProvider();
        var clinicId = Guid.NewGuid();
        var caller = new TestCurrentUser { Provider = doctor, AdministeredClinicIds = [clinicId, clinicId] };

        var scope = await new PatientAccessPolicy(caller).ResolveSearchScopeAsync();

        Assert.False(scope.AllPatients);
        Assert.Equal(doctor.Id, scope.ProviderId);
        Assert.Equal(clinicId, Assert.Single(scope.ClinicIds));
    }

    [Fact]
    public async Task ResolveSearchScopeAsync_IgnoresUnverifiedProviderProfile()
    {
        var scope = await new PatientAccessPolicy(new TestCurrentUser { Provider = NewPendingProvider() })
            .ResolveSearchScopeAsync();

        Assert.Null(scope.ProviderId);
        Assert.True(scope.IsEmpty);
    }

    [Fact]
    public async Task ResolveSearchScopeAsync_IsEmptyForPatient()
    {
        var scope = await new PatientAccessPolicy(new TestCurrentUser { Patient = NewPatient() }).ResolveSearchScopeAsync();

        Assert.True(scope.IsEmpty);
    }
}
