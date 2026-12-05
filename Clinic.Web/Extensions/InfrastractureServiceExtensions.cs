using Clinic.Application.Services;
using Clinic.Application.Services.Reports;
using Clinic.Web.Middlewares;
using System.Reflection;

namespace Clinic.Web.Extensions;

public static class InfrastractureServiceExtensions
{
    public static IServiceCollection AddInfrastractureService(this IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ClinicPortalScope>();
        services.AddScoped<IClinicDataScope>(sp => sp.GetRequiredService<ClinicPortalScope>());
        services.AddScoped<IClinicOnboarding, ClinicOnboarding>();
        services.AddScoped<IClinicPlanCatalog, ClinicPlanCatalog>();
        services.AddScoped<IClinicSubscriptionAccess, ClinicSubscriptionAccess>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IClinicBookingScope>(sp => new ClinicBookingScope(
            sp.GetRequiredService<IClinicDataScope>().ClinicId.GetValueOrDefault()));
        services.AddScoped<IClinicBookingConfiguration, ClinicBookingConfiguration>();
        services.AddScoped<IClinicBookingForceOperations, ClinicBookingForceOperations>();
        services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));
        services.AddScoped(typeof(IImageServices), typeof(ImageServices));

        return services;
    }
    private sealed record ClinicBookingScope(int ClinicId) : IClinicBookingScope;

    public static IServiceCollection AddServiceDependencies(this IServiceCollection services)
    {
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<ClinicBookingChangePreviewService>();
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<AppointmentAvailabilityService>();
        services.AddScoped<DeviceBookingService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<IPrescriptionService, PrescriptionService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IReportsService, ReportsService>();
        services.AddScoped<IVisitService, VisitService>();

        return services;
    }
    // Mapster Configuration
    public static IServiceCollection AddMapsterConfig(this IServiceCollection services)
    {
        var mappingConfig = TypeAdapterConfig.GlobalSettings;
        mappingConfig.Scan(Assembly.GetExecutingAssembly());

        return services;
    }
}
