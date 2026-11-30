using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Models;
using static ClinicManagement.Application.Tests.PolicyTestData;

namespace ClinicManagement.Application.Tests;

public class AppointmentAccessPolicyTests
{
    [Fact]
    public async Task RequireBookingPatientAsync_ReturnsSignedInPatient()
    {
        var patient = NewPatient();

        var result = await new AppointmentAccessPolicy(new TestCurrentUser { Patient = patient })
            .RequireBookingPatientAsync();

        Assert.Same(patient, result);
    }

    [Fact]
    public async Task RequireBookingPatientAsync_ForbidsUserWithoutPatientProfile()
    {
        await Assert.ThrowsAsync<ForbiddenException>(
            () => new AppointmentAccessPolicy(new TestCurrentUser { Provider = NewProvider() }).RequireBookingPatientAsync());
    }

    [Fact]
    public async Task ScopeSearchAsync_RejectsAnonymousUser()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => new AppointmentAccessPolicy(Anonymous()).ScopeSearchAsync(new AppointmentSearchQuery()));
    }

    [Fact]
    public async Task ScopeSearchAsync_LeavesAdministratorQueryUnchanged()
    {
        var query = new AppointmentSearchQuery(PatientId: Guid.NewGuid());

        var result = await new AppointmentAccessPolicy(Administrator()).ScopeSearchAsync(query);

        Assert.Same(query, result);
    }

    [Fact]
    public async Task ScopeSearchAsync_LeavesClinicAdminQueryForOwnClinicUnchanged()
    {
        var clinicId = Guid.NewGuid();
        var query = new AppointmentSearchQuery(ClinicId: clinicId);

        var result = await new AppointmentAccessPolicy(new TestCurrentUser { AdministeredClinicIds = [clinicId] })
            .ScopeSearchAsync(query);

        Assert.Same(query, result);
    }

    [Fact]
    public async Task ScopeSearchAsync_PinsPatientToOwnAppointments()
    {
        var patient = NewPatient();

        var result = await new AppointmentAccessPolicy(new TestCurrentUser { Patient = patient })
            .ScopeSearchAsync(new AppointmentSearchQuery());

        Assert.Equal(patient.Id, result.PatientId);
    }

    [Fact]
    public async Task ScopeSearchAsync_ForbidsPatientSearchingAnotherPatient()
    {
        var policy = new AppointmentAccessPolicy(new TestCurrentUser { Patient = NewPatient() });

        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => policy.ScopeSearchAsync(new AppointmentSearchQuery(PatientId: Guid.NewGuid())));

        Assert.Equal("Appointments of other patients or providers cannot be searched.", exception.Message);
    }

    [Fact]
    public async Task ScopeSearchAsync_PinsProviderToOwnAppointments()
    {
        var provider = NewProvider();

        var result = await new AppointmentAccessPolicy(new TestCurrentUser { Provider = provider })
            .ScopeSearchAsync(new AppointmentSearchQuery(ProviderIds: [provider.Id]));

        Assert.Equal(provider.Id, result.ProviderId);
        Assert.NotNull(result.ProviderIds);
        Assert.Equal(provider.Id, Assert.Single(result.ProviderIds));
    }

    [Fact]
    public async Task ScopeSearchAsync_ForbidsProviderListingAnotherProvider()
    {
        var provider = NewProvider();
        var policy = new AppointmentAccessPolicy(new TestCurrentUser { Provider = provider });

        await Assert.ThrowsAsync<ForbiddenException>(
            () => policy.ScopeSearchAsync(new AppointmentSearchQuery(ProviderIds: [provider.Id, Guid.NewGuid()])));
    }

    [Fact]
    public async Task ScopeSearchAsync_ForbidsUserWithoutAnyProfile()
    {
        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => new AppointmentAccessPolicy(new TestCurrentUser()).ScopeSearchAsync(new AppointmentSearchQuery()));

        Assert.Equal(
            "Appointment search requires a patient, a provider, or a clinic administrator.",
            exception.Message);
    }

    [Fact]
    public async Task EnsureCanViewAsync_AllowsAdministratorParticipantsAndClinicAdmin()
    {
        var patient = NewPatient();
        var provider = NewProvider();
        var appointment = NewAppointment(patient, provider);

        await new AppointmentAccessPolicy(Administrator()).EnsureCanViewAsync(appointment);
        await new AppointmentAccessPolicy(new TestCurrentUser { Patient = patient }).EnsureCanViewAsync(appointment);
        await new AppointmentAccessPolicy(new TestCurrentUser { Provider = provider }).EnsureCanViewAsync(appointment);
        await new AppointmentAccessPolicy(new TestCurrentUser { AdministeredClinicIds = [provider.ClinicId] })
            .EnsureCanViewAsync(appointment);
    }

    [Fact]
    public async Task EnsureCanViewAsync_ForbidsUnrelatedUser()
    {
        var appointment = NewAppointment(NewPatient(), NewProvider());
        var stranger = new TestCurrentUser { Patient = NewPatient(), AdministeredClinicIds = [Guid.NewGuid()] };

        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => new AppointmentAccessPolicy(stranger).EnsureCanViewAsync(appointment));

        Assert.Equal($"Appointment '{appointment.Id}' is not visible to the signed-in user.", exception.Message);
    }

    [Fact]
    public async Task EnsureCanViewAsync_RejectsAnonymousUser()
    {
        var appointment = NewAppointment(NewPatient(), NewProvider());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => new AppointmentAccessPolicy(Anonymous()).EnsureCanViewAsync(appointment));
    }

    [Fact]
    public async Task EnsureCanCancelAsync_AllowsBothParticipants()
    {
        var patient = NewPatient();
        var provider = NewProvider();
        var appointment = NewAppointment(patient, provider);

        await new AppointmentAccessPolicy(new TestCurrentUser { Patient = patient }).EnsureCanCancelAsync(appointment);
        await new AppointmentAccessPolicy(new TestCurrentUser { Provider = provider }).EnsureCanCancelAsync(appointment);
    }

    [Fact]
    public async Task EnsureCanCancelAsync_ForbidsAdministratorAndClinicAdmin()
    {
        var provider = NewProvider();
        var appointment = NewAppointment(NewPatient(), provider);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => new AppointmentAccessPolicy(Administrator()).EnsureCanCancelAsync(appointment));
        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => new AppointmentAccessPolicy(new TestCurrentUser { AdministeredClinicIds = [provider.ClinicId] })
                .EnsureCanCancelAsync(appointment));
        Assert.Equal("Only the appointment's patient or provider can cancel it.", exception.Message);
    }

    [Fact]
    public async Task EnsureCanRespondAsync_AllowsOnlyTheVerifiedProviderOfTheAppointment()
    {
        var provider = NewProvider();
        var appointment = NewAppointment(NewPatient(), provider);

        await new AppointmentAccessPolicy(new TestCurrentUser { Provider = provider }).EnsureCanRespondAsync(appointment);
        await Assert.ThrowsAsync<ForbiddenException>(
            () => new AppointmentAccessPolicy(new TestCurrentUser { Provider = NewProvider() })
                .EnsureCanRespondAsync(appointment));
        await Assert.ThrowsAsync<ForbiddenException>(
            () => new AppointmentAccessPolicy(Administrator()).EnsureCanRespondAsync(appointment));
    }

    [Fact]
    public async Task EnsureCanRespondAsync_ForbidsUnverifiedProviderOfTheAppointment()
    {
        var pending = NewPendingProvider();
        var appointment = NewAppointment(NewPatient(), pending);

        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => new AppointmentAccessPolicy(new TestCurrentUser { Provider = pending }).EnsureCanRespondAsync(appointment));

        Assert.Equal($"Provider '{pending.Id}' has not been verified.", exception.Message);
    }
}
