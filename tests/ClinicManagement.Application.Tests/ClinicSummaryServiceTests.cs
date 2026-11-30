using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Common.Settings;
using ClinicManagement.Application.Services;
using ClinicManagement.Domain.Entities;
using static ClinicManagement.Application.Tests.ClinicTestDoubles;

namespace ClinicManagement.Application.Tests;

public class ClinicSummaryServiceTests
{
    [Fact]
    public async Task GetClinicSummaryAsync_ThrowsNotFoundForUnknownClinic()
    {
        var service = CreateService(new FakeClinicRepository());

        await Assert.ThrowsAsync<ResourceNotFoundException>(() => service.GetClinicSummaryAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetClinicSummaryAsync_RequiresSignIn()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Riverside", "1 River Road", "555-0100");
        var service = CreateService(
            new FakeClinicRepository { ExistingClinic = clinic },
            currentUser: new TestCurrentUser { IsAuthenticated = false, Subject = null });

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetClinicSummaryAsync(clinic.Id));
    }

    [Fact]
    public async Task GetClinicSummaryAsync_CountsVerifiedProvidersRanksSpecialtiesAndPreviewsFive()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Riverside", "1 River Road", "555-0100");
        var providers = new FakeProviderRepository();
        (string First, string Last, string Specialty)[] roster =
        [
            ("Zed", "Adams", "Cardiology"),
            ("Amy", "Baker", "Neurology"),
            ("Cal", "Baker", "Cardiology"),
            ("Eve", "Carter", "Dermatology"),
            ("Gus", "Davis", "Oncology"),
            ("Hal", "Evans", "Pediatrics"),
            ("Ivy", "Fox", "Pediatrics")
        ];
        foreach (var (first, last, specialty) in roster)
            providers.Providers.Add(Provider.Create(Guid.NewGuid(), clinic.Id, first, last, specialty));
        var service = CreateService(new FakeClinicRepository { ExistingClinic = clinic }, providers);

        var summary = await service.GetClinicSummaryAsync(clinic.Id);

        Assert.Equal(clinic.Id, summary.Clinic.Id);
        Assert.Equal(7, summary.ProviderCount);
        Assert.Equal(["Cardiology", "Pediatrics", "Dermatology"], summary.TopSpecialties);
        Assert.Equal(
            ["Zed Adams", "Amy Baker", "Cal Baker", "Eve Carter", "Gus Davis"],
            summary.Providers.Select(provider => $"{provider.FirstName} {provider.LastName}").ToArray());
    }

    [Fact]
    public async Task GetClinicSummaryAsync_UsesTheUtcDayForTodayAppointments()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Riverside", "1 River Road", "555-0100");
        var status = new FakeStatusRepository { TodayAppointmentCount = 4 };
        var service = CreateService(
            new FakeClinicRepository { ExistingClinic = clinic },
            statusRepository: status,
            now: new DateTimeOffset(2030, 1, 2, 23, 30, 0, TimeSpan.Zero));

        var summary = await service.GetClinicSummaryAsync(clinic.Id);

        Assert.Equal(4, summary.TodayAppointmentCount);
        Assert.Equal(new DateTimeOffset(2030, 1, 2, 0, 0, 0, TimeSpan.Zero), status.ClinicCountsRequest?.TodayStart);
        Assert.Equal(new DateTimeOffset(2030, 1, 3, 0, 0, 0, TimeSpan.Zero), status.ClinicCountsRequest?.TodayEnd);
        Assert.Equal([clinic.Id], status.ClinicCountsRequest?.ClinicIds.ToArray() ?? []);
    }

    [Fact]
    public async Task GetClinicSummaryAsync_UsesTheClinicTimeZoneDayForTodayAppointments()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Riverside", "1 River Road", "555-0100");
        var status = new FakeStatusRepository();
        var service = CreateService(
            new FakeClinicRepository { ExistingClinic = clinic },
            statusRepository: status,
            now: new DateTimeOffset(2030, 1, 2, 23, 30, 0, TimeSpan.Zero),
            settings: new ClinicManagementSettings { ClinicTimeZone = "Asia/Colombo" });

        await service.GetClinicSummaryAsync(clinic.Id);

        var colombo = TimeSpan.FromHours(5.5);
        Assert.Equal(new DateTimeOffset(2030, 1, 3, 0, 0, 0, colombo), status.ClinicCountsRequest?.TodayStart);
        Assert.Equal(new DateTimeOffset(2030, 1, 4, 0, 0, 0, colombo), status.ClinicCountsRequest?.TodayEnd);
    }

    [Fact]
    public async Task GetClinicSummaryAsync_ReturnsEmptyListsForClinicWithoutVerifiedProviders()
    {
        var clinic = Clinic.Create(Guid.NewGuid(), "Riverside", "1 River Road", "555-0100");
        var service = CreateService(new FakeClinicRepository { ExistingClinic = clinic });

        var summary = await service.GetClinicSummaryAsync(clinic.Id);

        Assert.Equal(0, summary.ProviderCount);
        Assert.Empty(summary.TopSpecialties);
        Assert.Empty(summary.Providers);
    }

    private static ClinicSummaryService CreateService(
        FakeClinicRepository clinicRepository,
        FakeProviderRepository? providerRepository = null,
        TestCurrentUser? currentUser = null,
        FakeStatusRepository? statusRepository = null,
        DateTimeOffset? now = null,
        ClinicManagementSettings? settings = null) =>
        new(
            clinicRepository,
            providerRepository ?? new FakeProviderRepository(),
            statusRepository ?? new FakeStatusRepository(),
            currentUser ?? new TestCurrentUser { Roles = ["admin"] },
            settings ?? new ClinicManagementSettings(),
            new FixedTimeProvider(now ?? DefaultNow));

    private static readonly DateTimeOffset DefaultNow = new(2030, 1, 2, 9, 0, 0, TimeSpan.Zero);
}
