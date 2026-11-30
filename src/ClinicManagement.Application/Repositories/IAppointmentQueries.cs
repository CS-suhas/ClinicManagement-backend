using ClinicManagement.Application.Models;

namespace ClinicManagement.Application.Repositories;

/// <summary>Read-model queries that project appointments into list responses.</summary>
public interface IAppointmentQueries
{
    Task<(IReadOnlyList<AppointmentListResponse> Items, int TotalCount)> SearchAppointmentsAsync(
        AppointmentSearchQuery query,
        int offset);
    Task<IReadOnlyList<AppointmentListResponse>> GetUpcomingAppointmentsAsync(DateTimeOffset from, int count);
    Task<IReadOnlyList<AppointmentListResponse>> GetProviderAppointmentsInRangeAsync(
        Guid providerId,
        DateTimeOffset start,
        DateTimeOffset end,
        bool includeInactive);
}
