using ClinicManagement.Application.Common.Exceptions;
using ClinicManagement.Application.Common.Settings;
using ClinicManagement.Application.Services;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;
using ClinicManagement.Domain.Exceptions;
using static ClinicManagement.Application.Tests.AppointmentTestDoubles;

namespace ClinicManagement.Application.Tests;

public class ProviderAvailabilityServiceTests
{
    [Fact]
    public async Task GetProviderBusySlotsAsync_ReturnsActiveStartTimesOfTheUtcDayOnly()
    {
        var repository = new FakeAppointmentRepository();
        repository.ActiveStartTimes.AddRange(
        [
            new DateTimeOffset(2030, 1, 1, 23, 40, 0, TimeSpan.Zero),
            new DateTimeOffset(2030, 1, 2, 8, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2030, 1, 2, 15, 40, 0, TimeSpan.Zero),
            new DateTimeOffset(2030, 1, 3, 0, 0, 0, TimeSpan.Zero)
        ]);
        var service = CreateService(repository);

        var result = await service.GetProviderBusySlotsAsync(Guid.NewGuid(), "2030-01-02");

        Assert.Equal(new DateTimeOffset(2030, 1, 2, 0, 0, 0, TimeSpan.Zero), repository.ActiveStartTimeRange?.Start);
        Assert.Equal(new DateTimeOffset(2030, 1, 3, 0, 0, 0, TimeSpan.Zero), repository.ActiveStartTimeRange?.End);
        Assert.Equal(new DateOnly(2030, 1, 2), result.Date);
        Assert.Equal(20, result.AppointmentDurationMinutes);
        Assert.Equal(
            [new DateTimeOffset(2030, 1, 2, 8, 0, 0, TimeSpan.Zero), new DateTimeOffset(2030, 1, 2, 15, 40, 0, TimeSpan.Zero)],
            result.BusyStartTimes);
    }

    [Fact]
    public async Task GetProviderBusySlotsAsync_ThrowsNotFoundForUnknownProvider()
    {
        var repository = new FakeAppointmentRepository();
        var service = CreateService(
            repository,
            providerRepository: new FakeProviderRepository { ProviderMissing = true });

        await Assert.ThrowsAsync<ResourceNotFoundException>(
            () => service.GetProviderBusySlotsAsync(Guid.NewGuid(), "2030-01-02"));
        Assert.Null(repository.ActiveStartTimeRange);
    }

    [Fact]
    public async Task GetProviderBusySlotsAsync_ThrowsNotFoundForUnverifiedProvider()
    {
        var pending = Provider.Register(Guid.NewGuid(), Guid.NewGuid(), "New", "Doctor", "General");
        var service = CreateService(
            new FakeAppointmentRepository(),
            providerRepository: new FakeProviderRepository { ConfiguredProvider = pending });

        await Assert.ThrowsAsync<ResourceNotFoundException>(
            () => service.GetProviderBusySlotsAsync(pending.Id, "2030-01-02"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2030-02-30")]
    [InlineData("2030-1-5")]
    [InlineData("02/01/2030")]
    [InlineData("tomorrow")]
    public async Task GetProviderBusySlotsAsync_RejectsMissingOrInvalidDate(string? date)
    {
        var repository = new FakeAppointmentRepository();
        var service = CreateService(repository);

        var exception = await Assert.ThrowsAsync<DomainValidationException>(
            () => service.GetProviderBusySlotsAsync(Guid.NewGuid(), date));

        Assert.Equal("date", exception.PropertyName);
        Assert.Null(repository.ActiveStartTimeRange);
    }

    [Fact]
    public async Task GetProviderSummaryAsync_ThrowsNotFoundForUnknownProvider()
    {
        var service = CreateService(
            new FakeAppointmentRepository(),
            providerRepository: new FakeProviderRepository { ProviderMissing = true });

        await Assert.ThrowsAsync<ResourceNotFoundException>(() => service.GetProviderSummaryAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetProviderSummaryAsync_ThrowsNotFoundForUnverifiedProvider()
    {
        var pending = Provider.Register(Guid.NewGuid(), Guid.NewGuid(), "New", "Doctor", "General");
        var service = CreateService(
            new FakeAppointmentRepository(),
            providerRepository: new FakeProviderRepository { ConfiguredProvider = pending });

        await Assert.ThrowsAsync<ResourceNotFoundException>(() => service.GetProviderSummaryAsync(pending.Id));
    }

    [Fact]
    public async Task GetProviderSummaryAsync_SkipsBusySlotAndQueriesTheWindowInOneCall()
    {
        var repository = new FakeAppointmentRepository();
        repository.ActiveStartTimes.Add(SlotAt(2, 8, 0));
        var service = SummaryService(repository, now: SlotAt(2, 7, 0));

        var summary = await service.GetProviderSummaryAsync(SummaryProvider.Id);

        Assert.Equal(SlotAt(2, 8, 20), summary.NextAvailableStart);
        Assert.Equal((SlotAt(1, 23, 40), SlotAt(16, 0, 20)), repository.ActiveStartTimeRange);
    }

    [Fact]
    public async Task GetProviderSummaryAsync_NeverReturnsAStartBeforeNow()
    {
        var service = SummaryService(new FakeAppointmentRepository(), now: SlotAt(2, 9, 10));

        var summary = await service.GetProviderSummaryAsync(SummaryProvider.Id);

        Assert.Equal(SlotAt(2, 9, 20), summary.NextAvailableStart);
    }

    [Fact]
    public async Task GetProviderSummaryAsync_RollsToNextDayWhenTodayIsPastClosing()
    {
        var service = SummaryService(new FakeAppointmentRepository(), now: SlotAt(2, 16, 30));

        var summary = await service.GetProviderSummaryAsync(SummaryProvider.Id);

        Assert.Equal(SlotAt(3, 8, 0), summary.NextAvailableStart);
    }

    [Fact]
    public async Task GetProviderSummaryAsync_RollsToNextDayWhenTodayIsFullyBooked()
    {
        var repository = new FakeAppointmentRepository();
        repository.ActiveStartTimes.AddRange(DaySlotStarts(2));
        var service = SummaryService(repository, now: SlotAt(2, 7, 0));

        var summary = await service.GetProviderSummaryAsync(SummaryProvider.Id);

        Assert.Equal(SlotAt(3, 8, 0), summary.NextAvailableStart);
    }

    [Fact]
    public async Task GetProviderSummaryAsync_FindsTheLastDayOfTheFourteenDayWindow()
    {
        var repository = new FakeAppointmentRepository();
        repository.ActiveStartTimes.AddRange(Enumerable.Range(2, 13).SelectMany(DaySlotStarts));
        var service = SummaryService(repository, now: SlotAt(2, 7, 0));

        var summary = await service.GetProviderSummaryAsync(SummaryProvider.Id);

        Assert.Equal(SlotAt(15, 8, 0), summary.NextAvailableStart);
    }

    [Fact]
    public async Task GetProviderSummaryAsync_ReturnsNullWhenTheWholeWindowIsBooked()
    {
        var repository = new FakeAppointmentRepository();
        repository.ActiveStartTimes.AddRange(Enumerable.Range(2, 14).SelectMany(DaySlotStarts));
        var service = SummaryService(repository, now: SlotAt(2, 7, 0));

        var summary = await service.GetProviderSummaryAsync(SummaryProvider.Id);

        Assert.Null(summary.NextAvailableStart);
    }

    [Fact]
    public async Task GetProviderSummaryAsync_CountsTodaysActiveAppointmentsOnly()
    {
        var repository = new FakeAppointmentRepository();
        repository.ProviderAppointmentsInRange.Add(ListItem(SlotAt(2, 9, 0)));
        repository.ProviderAppointmentsInRange.Add(ListItem(SlotAt(2, 10, 0)));
        var service = SummaryService(repository, now: SlotAt(2, 7, 0));

        var summary = await service.GetProviderSummaryAsync(SummaryProvider.Id);

        Assert.Equal(2, summary.TodayAppointmentCount);
        Assert.Equal((SlotAt(2, 0, 0), SlotAt(3, 0, 0), false), repository.ProviderAppointmentsRequest);
        Assert.Equal(SummaryClinic.Id, summary.Clinic.Id);
    }

    [Fact]
    public async Task GetProviderSummaryAsync_IsAvailableWithoutSignIn()
    {
        // The service takes no ICurrentUser, so anonymous callers get the same answer.
        var service = SummaryService(new FakeAppointmentRepository(), now: SlotAt(2, 7, 0));

        var summary = await service.GetProviderSummaryAsync(SummaryProvider.Id);

        Assert.NotNull(summary.NextAvailableStart);
    }

    [Fact]
    public async Task GetProviderBusySlotsAsync_QueriesTheClinicTimeZoneDay()
    {
        var repository = new FakeAppointmentRepository();
        var service = CreateService(repository, clinicTimeZone: "Asia/Colombo");

        await service.GetProviderBusySlotsAsync(Guid.NewGuid(), "2030-01-02");

        var colombo = TimeSpan.FromHours(5.5);
        Assert.Equal(new DateTimeOffset(2030, 1, 2, 0, 0, 0, colombo), repository.ActiveStartTimeRange?.Start);
        Assert.Equal(new DateTimeOffset(2030, 1, 3, 0, 0, 0, colombo), repository.ActiveStartTimeRange?.End);
    }

    [Fact]
    public async Task GetProviderSummaryAsync_FindsSlotsInTheClinicTimeZone()
    {
        var colombo = TimeSpan.FromHours(5.5);
        var service = CreateService(
            new FakeAppointmentRepository(),
            providerRepository: new FakeProviderRepository { ConfiguredProvider = SummaryProvider },
            now: new DateTimeOffset(2030, 1, 2, 10, 50, 0, TimeSpan.Zero),
            clinicTimeZone: "Asia/Colombo");

        var summary = await service.GetProviderSummaryAsync(SummaryProvider.Id);

        Assert.Equal(new DateTimeOffset(2030, 1, 3, 8, 0, 0, colombo), summary.NextAvailableStart);
    }

    private static readonly Clinic SummaryClinic = Clinic.Create(Guid.NewGuid(), "Riverside", "1 River Road", "555-0100");
    private static readonly Provider SummaryProvider = Provider.Create(Guid.NewGuid(), "Alan", "Turing", "Computing", SummaryClinic);

    private static ProviderAvailabilityService SummaryService(
        FakeAppointmentRepository repository,
        DateTimeOffset now) =>
        CreateService(
            repository,
            providerRepository: new FakeProviderRepository { ConfiguredProvider = SummaryProvider },
            now: now);

    private static DateTimeOffset SlotAt(int day, int hour, int minute) =>
        new(2030, 1, day, hour, minute, 0, TimeSpan.Zero);

    private static IEnumerable<DateTimeOffset> DaySlotStarts(int day)
    {
        for (var start = SlotAt(day, 8, 0); start.AddMinutes(20) <= SlotAt(day, 16, 0); start = start.AddMinutes(20))
            yield return start;
    }

    private static ClinicManagement.Application.Models.AppointmentListResponse ListItem(DateTimeOffset when) =>
        new(
            Guid.NewGuid(), Guid.NewGuid(), "Ada Lovelace",
            SummaryProvider.Id, "Alan Turing", "Computing",
            SummaryClinic.Id, "Riverside",
            when, null, AppointmentStatus.CONFIRMED, 0, null, when, when);

    private static ProviderAvailabilityService CreateService(
        FakeAppointmentRepository appointmentRepository,
        FakeProviderRepository? providerRepository = null,
        DateTimeOffset? now = null,
        string clinicTimeZone = "UTC") =>
        new(
            appointmentRepository,
            appointmentRepository,
            providerRepository ?? new FakeProviderRepository(),
            new ClinicManagementSettings { DefaultAppointmentDurationMinutes = 20, ClinicTimeZone = clinicTimeZone },
            new FixedTimeProvider(now ?? CurrentTime));
}
