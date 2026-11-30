using ClinicManagement.Application.Common.Settings;
using ClinicManagement.Application.Scheduling;
using ClinicManagement.Domain.Exceptions;
using static ClinicManagement.Application.Tests.AppointmentTestDoubles;

namespace ClinicManagement.Application.Tests;

public class AppointmentSchedulingPolicyTests
{
    private static readonly ClinicManagementSettings Settings = new()
    {
        DefaultAppointmentDurationMinutes = 20,
        DefaultClinicStartTime = new TimeOnly(8, 0),
        DefaultClinicEndTime = new TimeOnly(16, 0)
    };

    private static DateTimeOffset At(int day, int hour, int minute) =>
        new(2030, 1, day, hour, minute, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(8, 0)]
    [InlineData(12, 0)]
    [InlineData(15, 40)]
    public void EnsureWithinClinicHours_AcceptsStartAtOpeningThroughEndAtClosing(int hour, int minute)
    {
        var policy = new AppointmentSchedulingPolicy(Settings, new FakeAppointmentRepository());

        policy.EnsureWithinClinicHours(At(2, hour, minute));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(7, 59)]
    [InlineData(15, 41)]
    [InlineData(16, 0)]
    public void EnsureWithinClinicHours_RejectsStartBeforeOpeningOrEndAfterClosing(int hour, int minute)
    {
        var policy = new AppointmentSchedulingPolicy(Settings, new FakeAppointmentRepository());

        var exception = Assert.Throws<AppointmentOutsideClinicHoursException>(
            () => policy.EnsureWithinClinicHours(At(2, hour, minute)));

        Assert.Equal(new TimeOnly(8, 0), exception.DefaultClinicStartTime);
        Assert.Equal(new TimeOnly(16, 0), exception.DefaultClinicEndTime);
        Assert.Equal("AppointmentDateTime", exception.PropertyName);
    }

    private static readonly ClinicManagementSettings ColomboSettings = new()
    {
        DefaultAppointmentDurationMinutes = 20,
        DefaultClinicStartTime = new TimeOnly(8, 0),
        DefaultClinicEndTime = new TimeOnly(16, 0),
        ClinicTimeZone = "Asia/Colombo"
    };

    [Theory]
    [InlineData("2030-01-02T08:00:00+05:30")]
    [InlineData("2030-01-02T02:30:00Z")]
    [InlineData("2030-01-02T10:10:00Z")]
    public void EnsureWithinClinicHours_UsesClinicTimeZoneWallClock(string when)
    {
        var policy = new AppointmentSchedulingPolicy(ColomboSettings, new FakeAppointmentRepository());

        policy.EnsureWithinClinicHours(DateTimeOffset.Parse(when, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("2030-01-02T07:59:00+05:30")]
    [InlineData("2030-01-02T11:00:00Z")]
    [InlineData("2030-01-02T10:11:00Z")]
    public void EnsureWithinClinicHours_RejectsTimesOutsideClinicTimeZoneHours(string when)
    {
        var policy = new AppointmentSchedulingPolicy(ColomboSettings, new FakeAppointmentRepository());

        Assert.Throws<AppointmentOutsideClinicHoursException>(
            () => policy.EnsureWithinClinicHours(DateTimeOffset.Parse(when, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void EnsureWithinClinicHours_RejectsAppointmentCrossingMidnight()
    {
        var allDay = new ClinicManagementSettings
        {
            DefaultAppointmentDurationMinutes = 20,
            DefaultClinicStartTime = TimeOnly.MinValue,
            DefaultClinicEndTime = TimeOnly.MaxValue
        };
        var policy = new AppointmentSchedulingPolicy(allDay, new FakeAppointmentRepository());

        Assert.Throws<AppointmentOutsideClinicHoursException>(
            () => policy.EnsureWithinClinicHours(At(2, 23, 50)));
    }

    [Fact]
    public void EnsureWithinClinicHours_AcceptsAppointmentEndingJustBeforeMidnight()
    {
        var allDay = new ClinicManagementSettings
        {
            DefaultAppointmentDurationMinutes = 20,
            DefaultClinicStartTime = TimeOnly.MinValue,
            DefaultClinicEndTime = TimeOnly.MaxValue
        };
        var policy = new AppointmentSchedulingPolicy(allDay, new FakeAppointmentRepository());

        policy.EnsureWithinClinicHours(At(2, 23, 39));
    }

    [Fact]
    public async Task EnsureNoProviderOverlapAsync_QueriesOneDurationEitherSideOfTheRequestedTime()
    {
        var repository = new FakeAppointmentRepository();
        var policy = new AppointmentSchedulingPolicy(Settings, repository);
        var providerId = Guid.NewGuid();
        var excludedId = Guid.NewGuid();

        await policy.EnsureNoProviderOverlapAsync(providerId, At(2, 10, 0), excludedId);

        Assert.Equal((providerId, At(2, 9, 40), At(2, 10, 20), (Guid?)excludedId), repository.LastOverlapQuery);
    }

    [Fact]
    public async Task EnsureNoProviderOverlapAsync_RejectsAppointmentWithinOneDuration()
    {
        var providerId = Guid.NewGuid();
        var repository = new FakeAppointmentRepository();
        repository.ProviderAppointments.Add(CreateExistingAppointment(providerId, Guid.NewGuid(), At(2, 10, 19)));
        var policy = new AppointmentSchedulingPolicy(Settings, repository);

        var exception = await Assert.ThrowsAsync<ProviderAppointmentOverlapException>(
            () => policy.EnsureNoProviderOverlapAsync(providerId, At(2, 10, 0), null));

        Assert.Equal(providerId, exception.ProviderId);
        Assert.Null(repository.LastOverlapQuery?.ExcludedAppointmentId);
    }

    [Fact]
    public async Task EnsureNoProviderOverlapAsync_AllowsAppointmentsExactlyOneDurationApart()
    {
        var providerId = Guid.NewGuid();
        var repository = new FakeAppointmentRepository();
        repository.ProviderAppointments.Add(CreateExistingAppointment(providerId, Guid.NewGuid(), At(2, 9, 40)));
        repository.ProviderAppointments.Add(CreateExistingAppointment(providerId, Guid.NewGuid(), At(2, 10, 20)));
        var policy = new AppointmentSchedulingPolicy(Settings, repository);

        await policy.EnsureNoProviderOverlapAsync(providerId, At(2, 10, 0), null);
    }

    [Fact]
    public async Task EnsureNoProviderOverlapAsync_IgnoresOtherProvidersAppointments()
    {
        var repository = new FakeAppointmentRepository();
        repository.ProviderAppointments.Add(CreateExistingAppointment(Guid.NewGuid(), Guid.NewGuid(), At(2, 10, 0)));
        var policy = new AppointmentSchedulingPolicy(Settings, repository);

        await policy.EnsureNoProviderOverlapAsync(Guid.NewGuid(), At(2, 10, 0), null);
    }

    [Fact]
    public async Task EnsureNoProviderOverlapAsync_IgnoresTheExcludedAppointment()
    {
        var providerId = Guid.NewGuid();
        var existing = CreateExistingAppointment(providerId, Guid.NewGuid(), At(2, 10, 0));
        var repository = new FakeAppointmentRepository();
        repository.ProviderAppointments.Add(existing);
        var policy = new AppointmentSchedulingPolicy(Settings, repository);

        await policy.EnsureNoProviderOverlapAsync(providerId, At(2, 10, 5), existing.Id);

        Assert.Equal(existing.Id, repository.LastOverlapQuery?.ExcludedAppointmentId);
    }

    [Fact]
    public async Task EnsureNoProviderOverlapAsync_StillRejectsOtherOverlapsWhenExcludingAnId()
    {
        var providerId = Guid.NewGuid();
        var existing = CreateExistingAppointment(providerId, Guid.NewGuid(), At(2, 10, 0));
        var repository = new FakeAppointmentRepository();
        repository.ProviderAppointments.Add(existing);
        repository.ProviderAppointments.Add(CreateExistingAppointment(providerId, Guid.NewGuid(), At(2, 10, 10)));
        var policy = new AppointmentSchedulingPolicy(Settings, repository);

        await Assert.ThrowsAsync<ProviderAppointmentOverlapException>(
            () => policy.EnsureNoProviderOverlapAsync(providerId, At(2, 10, 5), existing.Id));
    }
}
