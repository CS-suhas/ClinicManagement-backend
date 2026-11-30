using ClinicManagement.Infrastructure;
using ClinicManagement.Application;
using ClinicManagement.Api.Endpoints;
using ClinicManagement.Api.Middleware;
using ClinicManagement.Api.Security;
using ClinicManagement.Application.Common.Settings;
using Microsoft.Extensions.Options;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services
    .AddOptions<ClinicManagementSettings>()
    .BindConfiguration(ClinicManagementSettings.SectionName)
    .Validate(
        settings => settings.DefaultAppointmentDurationMinutes > 0,
        "Default appointment duration must be greater than zero.")
    .Validate(
        settings => settings.DefaultClinicEndTime > settings.DefaultClinicStartTime,
        "Default clinic end time must be after its start time.")
    .Validate(
        settings => TimeZoneInfo.TryFindSystemTimeZoneById(settings.ClinicTimeZone, out _),
        "Clinic time zone must be a known IANA time zone id.")
    .ValidateOnStart();
builder.Services.AddSingleton(
    serviceProvider => serviceProvider.GetRequiredService<IOptions<ClinicManagementSettings>>().Value);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddClinicManagementOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddClinicAuthentication(builder.Configuration);
var corsAllowedOrigins = FrontendCors.ResolveAllowedOrigins(
    builder.Configuration[FrontendCors.SettingName],
    builder.Environment.IsDevelopment());
builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCors.PolicyName, policy =>
        policy.WithOrigins(corsAllowedOrigins)
            .WithMethods(FrontendCors.AllowedMethods)
            .WithHeaders(FrontendCors.AllowedHeaders)
            .AllowCredentials());
});

var app = builder.Build();
app.UseExceptionHandler();
app.UseCors(FrontendCors.PolicyName);
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Clinic Management API v1");
        options.DocumentTitle = "Clinic Management API";
    });
}

app.MapPatientEndpoints();
app.MapMeEndpoints();
app.MapAppointmentEndpoints();
app.MapAllergyTypeEndpoints();
app.MapClinicEndpoints();
app.MapProviderEndpoints();
app.MapReferenceDataEndpoints();
app.MapStatusEndpoints();
app.MapSearchEndpoints();
app.MapUserRoleEndpoints();
app.MapControllers();
app.MapHealthChecks("/health");
app.Run();

public partial class Program { }
