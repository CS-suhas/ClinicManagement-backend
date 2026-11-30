using ClinicManagement.Application.Models;
using ClinicManagement.Application.Repositories;
using ClinicManagement.Domain.Entities;
using ClinicManagement.Domain.Enums;

namespace ClinicManagement.Application.Tests;

/// <summary>Hand-written fakes shared by the clinic service tests.</summary>
internal static class ClinicTestDoubles
{
    internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    internal sealed class FakeStatusRepository : IStatusRepository
    {
        public int TodayAppointmentCount { get; init; }
        public (IReadOnlyCollection<Guid> ClinicIds, DateTimeOffset TodayStart, DateTimeOffset TodayEnd)? ClinicCountsRequest { get; private set; }

        public Task<DashboardScopeCounts> GetClinicCountsAsync(
            IReadOnlyCollection<Guid> clinicIds,
            DateTimeOffset todayStart,
            DateTimeOffset todayEnd)
        {
            ClinicCountsRequest = (clinicIds, todayStart, todayEnd);
            return Task.FromResult(new DashboardScopeCounts(1, 0, 0, 0, TodayAppointmentCount));
        }

        public Task<StatusStatistics> GetStatisticsAsync() => throw new NotSupportedException();
        public Task<DashboardResponse> GetDashboardAsync(DateTimeOffset now) => throw new NotSupportedException();
        public Task<DashboardScopeCounts> GetPlatformCountsAsync(DateTimeOffset todayStart, DateTimeOffset todayEnd) =>
            throw new NotSupportedException();
        public Task<DoctorDashboardSection> GetDoctorDashboardAsync(
            Guid providerId,
            DateTimeOffset now,
            DateTimeOffset todayStart,
            DateTimeOffset todayEnd,
            DateTimeOffset weekEnd) => throw new NotSupportedException();
        public Task<PatientDashboardSection> GetPatientDashboardAsync(Guid patientId, DateTimeOffset now) =>
            throw new NotSupportedException();
    }

    internal sealed class FakeClinicAdminRepository : IClinicAdminRepository
    {
        public bool AlreadyAdmin { get; init; }
        public ClinicAdmin? Added { get; private set; }

        public Task<bool> IsAdminOfClinicAsync(Guid userId, Guid clinicId) =>
            Task.FromResult(AlreadyAdmin);

        public Task<IReadOnlyList<Guid>> GetClinicIdsAsync(Guid userId) =>
            Task.FromResult<IReadOnlyList<Guid>>([]);

        public Task AddAsync(ClinicAdmin clinicAdmin)
        {
            Added = clinicAdmin;
            return Task.CompletedTask;
        }
    }

    internal sealed class FakeClinicRepository : IClinicRepository
    {
        public Clinic? AddedClinic { get; private set; }
        public Clinic? ExistingClinic { get; init; }
        public Clinic? UpdatedClinic { get; private set; }
        public Guid? DeletedClinicId { get; private set; }

        public Task<Clinic?> GetClinicByIdAsync(Guid clinicId) =>
            Task.FromResult(ExistingClinic?.Id == clinicId ? ExistingClinic : null);
        public List<Clinic> AllClinics { get; } = [];
        public Task<IEnumerable<Clinic>> GetAllClinicsAsync() =>
            Task.FromResult<IEnumerable<Clinic>>(AllClinics.ToList());
        public Task<Guid> AddClinicAsync(Clinic clinic)
        {
            AddedClinic = clinic;
            return Task.FromResult(clinic.Id);
        }
        public Task<Guid> UpdateClinicAsync(Clinic clinic)
        {
            UpdatedClinic = clinic;
            return Task.FromResult(clinic.Id);
        }
        public Task<Guid> DeleteClinicAsync(Guid clinicId)
        {
            DeletedClinicId = clinicId;
            return Task.FromResult(clinicId);
        }
        public Task<bool> ClinicExistsAsync(Guid clinicId) =>
            Task.FromResult(ExistingClinic?.Id == clinicId);
        public Task<(IReadOnlyList<Clinic> Items, int TotalCount)> SearchClinicsAsync(
            ClinicManagement.Application.Models.PageQuery query,
            int offset) =>
            Task.FromResult<(IReadOnlyList<Clinic> Items, int TotalCount)>(
                (AllClinics.Skip(offset).Take(query.PageSize).ToList(), AllClinics.Count));
    }

    internal sealed class FakeProviderRepository : IProviderRepository
    {
        public Task<IReadOnlyDictionary<Guid, int>> GetVerifiedProviderCountsByClinicAsync() =>
            Task.FromResult<IReadOnlyDictionary<Guid, int>>(Providers
                .Where(provider => provider.VerificationStatus == ClinicManagement.Domain.Enums.ProviderVerificationStatus.VERIFIED)
                .GroupBy(provider => provider.ClinicId)
                .ToDictionary(group => group.Key, group => group.Count()));
        public Task<(IReadOnlyList<ClinicManagement.Application.Models.ProviderPatientRosterItem> Items, int TotalCount)>
            SearchPatientRosterAsync(
                Guid providerId,
                ClinicManagement.Application.Models.PageQuery query,
                int offset,
                DateTimeOffset now) => throw new NotSupportedException();
        public Task<Provider?> GetByUserIdAsync(Guid userId) => Task.FromResult<Provider?>(null);
        public Task<(IReadOnlyList<Provider> Items, int TotalCount)> SearchPublicProvidersAsync(
            ClinicManagement.Application.Models.PageQuery query,
            int offset,
            Guid? clinicId) => throw new NotSupportedException();
        public Task<bool> TryUpdateVerificationStatusAsync(
            Guid providerId,
            ClinicManagement.Domain.Enums.ProviderVerificationStatus expected,
            ClinicManagement.Domain.Enums.ProviderVerificationStatus next) => throw new NotSupportedException();
        public List<Provider> Providers { get; } = [];

        public Task<Provider?> GetProviderByIdAsync(Guid providerId) => Task.FromResult<Provider?>(null);
        public Task<IEnumerable<Provider>> GetAllProvidersAsync() =>
            Task.FromResult<IEnumerable<Provider>>(Providers);
        public Task<IEnumerable<Provider>> GetProvidersByClinicIdAsync(Guid clinicId) =>
            Task.FromResult<IEnumerable<Provider>>(Providers.Where(provider => provider.ClinicId == clinicId));
        public Task<Guid> AddProviderAsync(Provider provider, Guid clinicId) => Task.FromResult(provider.Id);
        public Task<Guid> UpdateProviderAsync(Provider provider, Guid clinicId) => Task.FromResult(provider.Id);
        public Task<Guid> DeleteProviderAsync(Guid providerId) => Task.FromResult(providerId);
        public Task<bool> HasAppointmentsAsync(Guid providerId) => Task.FromResult(false);
        public Task<(IReadOnlyList<Provider> Items, int TotalCount)> SearchProvidersAsync(
            ClinicManagement.Application.Models.PageQuery query,
            int offset,
            Guid? clinicId,
            ClinicManagement.Domain.Enums.ProviderVerificationStatus? verificationStatus = null) =>
            throw new NotSupportedException();
    }

    internal sealed class FakeAppointmentRepository : IAppointmentRepository
    {
        public Task<IReadOnlyList<DateTimeOffset>> GetActiveStartTimesInRangeAsync(
            Guid providerId,
            DateTimeOffset start,
            DateTimeOffset end) => throw new NotSupportedException();

        public Task<bool> TryUpdateStatusAsync(
            Guid appointmentId,
            ClinicManagement.Domain.Enums.AppointmentStatus expected,
            ClinicManagement.Domain.Enums.AppointmentStatus next) => throw new NotSupportedException();
        public Task<IReadOnlyList<ClinicManagement.Application.Models.AppointmentListResponse>>
            GetProviderAppointmentsInRangeAsync(
                Guid providerId,
                DateTimeOffset start,
                DateTimeOffset end,
                bool includeInactive) => throw new NotSupportedException();
        public List<Appointment> Appointments { get; } = [];

        public Task<Appointment?> GetAppointmentByIdAsync(Guid appointmentId) =>
            Task.FromResult<Appointment?>(null);
        public Task<IEnumerable<Appointment>> GetAllAppointmentsAsync() =>
            Task.FromResult<IEnumerable<Appointment>>(Appointments);
        public Task<Guid> AddAppointmentAsync(Appointment appointment, Guid patientId, Guid providerId) =>
            Task.FromResult(appointment.Id);
        public Task<Guid> UpdateAppointmentAsync(Appointment appointment, Guid patientId, Guid providerId) =>
            Task.FromResult(appointment.Id);
        public Task<Guid> DeleteAppointmentAsync(Guid appointmentId) => Task.FromResult(appointmentId);
        public Task<IEnumerable<Appointment>> GetAppointmentsByProviderIdAsync(Guid providerId) =>
            Task.FromResult<IEnumerable<Appointment>>(Appointments.Where(a => a.ProviderId == providerId));
        public Task<IEnumerable<Appointment>> GetAppointmentsByPatientIdAsync(Guid patientId) =>
            Task.FromResult<IEnumerable<Appointment>>(Appointments.Where(a => a.PatientId == patientId));
        public Task<IEnumerable<Appointment>> GetAppointmentsByClinicIdAsync(Guid clinicId) =>
            Task.FromResult<IEnumerable<Appointment>>(Appointments.Where(a => a.Provider.ClinicId == clinicId));
        public Task<(IReadOnlyList<ClinicManagement.Application.Models.AppointmentListResponse> Items, int TotalCount)>
            SearchAppointmentsAsync(ClinicManagement.Application.Models.AppointmentSearchQuery query, int offset) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<ClinicManagement.Application.Models.AppointmentListResponse>>
            GetUpcomingAppointmentsAsync(DateTimeOffset from, int count) => throw new NotSupportedException();
        public Task<bool> HasProviderAppointmentOverlapAsync(
            Guid providerId,
            DateTimeOffset appointmentStart,
            DateTimeOffset appointmentEnd,
            Guid? excludedAppointmentId) => throw new NotSupportedException();
    }
}
