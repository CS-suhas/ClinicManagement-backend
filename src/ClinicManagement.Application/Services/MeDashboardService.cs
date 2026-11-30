using ClinicManagement.Application.Common;
using ClinicManagement.Application.Common.Settings;
using ClinicManagement.Application.Interfaces;
using ClinicManagement.Application.Models;
using ClinicManagement.Application.Repositories;

namespace ClinicManagement.Application.Services;

public sealed class MeDashboardService(
    IStatusRepository statusRepository,
    ICurrentUser currentUser,
    ClinicManagementSettings clinicSettings,
    TimeProvider timeProvider) : IMeDashboardService
{
    public async Task<MeDashboardResponse> GetDashboardAsync()
    {
        currentUser.RequireAuthenticated();

        var now = timeProvider.GetUtcNow();
        var zone = clinicSettings.TimeZone;
        var today = zone.Today(now);
        var todayStart = zone.StartOfDay(today);
        var todayEnd = zone.StartOfDay(today.AddDays(1));
        var weekEnd = zone.StartOfDay(today.AddDays(7));

        AdminDashboardSection? admin = null;
        if (currentUser.IsInRole(Roles.Admin))
        {
            var counts = await statusRepository.GetPlatformCountsAsync(todayStart, todayEnd);
            admin = new AdminDashboardSection(
                counts.ClinicCount,
                counts.ProviderCount,
                counts.PatientCount,
                counts.PendingProviderVerificationCount,
                counts.TodayAppointmentCount);
        }

        ClinicAdminDashboardSection? clinicAdmin = null;
        if (currentUser.IsInRole(Roles.ClinicAdmin))
        {
            var clinicIds = await currentUser.GetAdministeredClinicIdsAsync();
            var counts = clinicIds.Count == 0
                ? new DashboardScopeCounts(0, 0, 0, 0, 0)
                : await statusRepository.GetClinicCountsAsync(clinicIds, todayStart, todayEnd);
            clinicAdmin = new ClinicAdminDashboardSection(
                counts.ClinicCount,
                counts.ProviderCount,
                counts.PatientCount,
                counts.PendingProviderVerificationCount,
                counts.TodayAppointmentCount);
        }

        DoctorDashboardSection? doctor = null;
        if (currentUser.IsInRole(Roles.Doctor) && await currentUser.GetProviderAsync() is { } provider)
            doctor = await statusRepository.GetDoctorDashboardAsync(provider.Id, now, todayStart, todayEnd, weekEnd);

        PatientDashboardSection? patient = null;
        if (currentUser.IsInRole(Roles.Patient) && await currentUser.GetPatientAsync() is { } linkedPatient)
            patient = await statusRepository.GetPatientDashboardAsync(linkedPatient.Id, now);

        return new MeDashboardResponse(admin, clinicAdmin, doctor, patient);
    }
}
