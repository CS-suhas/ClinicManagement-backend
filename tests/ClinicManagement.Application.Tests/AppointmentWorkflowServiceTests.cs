using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Services;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using ClinicManagement.Domain.Exceptions;
using static ClinicManagement.Application.Tests.AppointmentTestDoubles;

namespace ClinicManagement.Application.Tests;

public class AppointmentWorkflowServiceTests
{
    [Fact]
    public async Task ConfirmAppointmentAsync_MovesRequestedAppointmentToConfirmed()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(
                request.ProviderId, request.PatientId, CurrentTime.AddHours(2), request.Id)
        };
        var service = CreateService(repository, currentUser: ProviderUser(request.ProviderId));

        await service.ConfirmAppointmentAsync(request.Id);

        Assert.Equal((AppointmentStatus.REQUESTED, AppointmentStatus.CONFIRMED), repository.StatusChange);
    }

    [Fact]
    public async Task CancelAppointmentAsync_UsesTheStoredStatusAsTheExpectedOne()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var appointment = CreateExistingAppointment(
            request.ProviderId, request.PatientId, CurrentTime.AddHours(2), request.Id);
        appointment.Confirm(CurrentTime);
        var repository = new FakeAppointmentRepository { AppointmentById = appointment };
        var service = CreateService(repository, currentUser: PatientUser(request.PatientId));

        await service.CancelAppointmentAsync(request.Id);

        Assert.Equal((AppointmentStatus.CONFIRMED, AppointmentStatus.CANCELLED), repository.StatusChange);
    }

    [Fact]
    public async Task CompleteAppointmentAsync_RejectsAppointmentThatWasNeverConfirmed()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(
                request.ProviderId, request.PatientId, CurrentTime.AddHours(2), request.Id)
        };
        var service = CreateService(repository, currentUser: ProviderUser(request.ProviderId));

        await Assert.ThrowsAsync<InvalidStatusTransitionException>(
            () => service.CompleteAppointmentAsync(request.Id));

        Assert.Null(repository.StatusChange);
    }

    [Fact]
    public async Task ConfirmAppointmentAsync_ThrowsConflictWhenStatusChangedConcurrently()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var repository = new FakeAppointmentRepository
        {
            StatusChangeSucceeds = false,
            AppointmentById = CreateExistingAppointment(
                request.ProviderId, request.PatientId, CurrentTime.AddHours(2), request.Id)
        };
        var service = CreateService(repository, currentUser: ProviderUser(request.ProviderId));

        await Assert.ThrowsAsync<ConcurrentModificationException>(
            () => service.ConfirmAppointmentAsync(request.Id));
    }

    [Fact]
    public async Task DeclineAppointmentAsync_ThrowsNotFoundForUnknownAppointment()
    {
        var service = CreateService(new FakeAppointmentRepository());

        await Assert.ThrowsAsync<ResourceNotFoundException>(
            () => service.DeclineAppointmentAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ConfirmAppointmentAsync_ForbidsProviderThatDoesNotOwnAppointment()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(
                request.ProviderId, request.PatientId, CurrentTime.AddHours(2), request.Id)
        };
        var service = CreateService(repository, currentUser: ProviderUser(Guid.NewGuid()));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.ConfirmAppointmentAsync(request.Id));

        Assert.Null(repository.StatusChange);
    }

    [Fact]
    public async Task DeclineAppointmentAsync_ForbidsUnverifiedProvider()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(
                request.ProviderId, request.PatientId, CurrentTime.AddHours(2), request.Id)
        };
        var pending = Provider.Register(request.ProviderId, Guid.NewGuid(), "Grace", "Hopper", "Computing");
        var service = CreateService(repository, currentUser: new TestCurrentUser { Provider = pending });

        await Assert.ThrowsAsync<ForbiddenException>(() => service.DeclineAppointmentAsync(request.Id));

        Assert.Null(repository.StatusChange);
    }

    [Fact]
    public async Task CancelAppointmentAsync_RejectsUnrelatedProvider()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(request.ProviderId, request.PatientId, CurrentTime.AddHours(2), request.Id)
        };
        var service = CreateService(repository, currentUser: ProviderUser(Guid.NewGuid()));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.CancelAppointmentAsync(request.Id));

        Assert.Null(repository.StatusChange);
    }

    [Fact]
    public async Task CancelAppointmentAsync_AllowsTheBookingPatient()
    {
        var request = CreateRequest(CurrentTime.AddHours(2));
        var repository = new FakeAppointmentRepository
        {
            AppointmentById = CreateExistingAppointment(request.ProviderId, request.PatientId, CurrentTime.AddHours(2), request.Id)
        };
        var service = CreateService(repository, currentUser: PatientUser(request.PatientId));

        await service.CancelAppointmentAsync(request.Id);

        Assert.NotNull(repository.StatusChange);
    }

    private static AppointmentWorkflowService CreateService(
        FakeAppointmentRepository appointmentRepository,
        TestCurrentUser? currentUser = null) =>
        new(
            appointmentRepository,
            appointmentRepository,
            new AppointmentAccessPolicy(currentUser ?? new TestCurrentUser { Patient = DefaultPatient }),
            new FixedTimeProvider(CurrentTime));
}
