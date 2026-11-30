using Microsoft.Extensions.DependencyInjection;
using ClinicManagement.Application.Authorization;
using ClinicManagement.Application.Scheduling;
using ClinicManagement.Application.Services;
using ClinicManagement.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ClinicManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton<TimeProvider>(TimeProvider.System);
        services.AddScoped<IAppointmentAccessPolicy, AppointmentAccessPolicy>();
        services.AddScoped<IPatientAccessPolicy, PatientAccessPolicy>();
        services.AddScoped<IClinicAccessPolicy, ClinicAccessPolicy>();
        services.AddScoped<IProviderAccessPolicy, ProviderAccessPolicy>();
        services.AddScoped<IAppointmentSchedulingPolicy, AppointmentSchedulingPolicy>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<IPatientSummaryService, PatientSummaryService>();
        services.AddScoped<IPatientAllergyService, PatientAllergyService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IAppointmentWorkflowService, AppointmentWorkflowService>();
        services.AddScoped<IProviderAvailabilityService, ProviderAvailabilityService>();
        services.AddScoped<IAllergyTypeService, AllergyTypeService>();
        services.AddScoped<IClinicService, ClinicService>();
        services.AddScoped<IClinicSummaryService, ClinicSummaryService>();
        services.AddScoped<IClinicAdminService, ClinicAdminService>();
        services.AddScoped<IProviderService, ProviderService>();
        services.AddScoped<IStatusService, StatusService>();
        services.AddScoped<IMeService, MeService>();
        services.AddScoped<IMeDashboardService, MeDashboardService>();
        services.AddScoped<ISearchService, SearchService>();
        services.AddScoped<IUserRoleService, UserRoleService>();

        return services;
    }
}