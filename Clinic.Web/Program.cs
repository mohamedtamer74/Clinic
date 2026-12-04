using Clinic.Application.Services.Jobs;
using Clinic.Infrastructure.DataConfig.Interceptors;
using Clinic.Web.Extensions;
using Clinic.Web.Filters;
using Clinic.Web.Hubs;
using Clinic.Web.Jobs;
using Clinic.Web.Middlewares;
using Hangfire;
using Hangfire.SqlServer;
using Microsoft.Extensions.FileProviders;
using UoN.ExpressiveAnnotations.NetCore.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter());
    options.Filters.Add<AutoValidateAntiforgeryTokenAttribute>();
    options.Filters.Add<RequireClinicSetupFilter>();
    options.Filters.Add<WorkflowConcurrencyFilter>();
});

builder.Services.AddSignalR();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ClinicExceptionHandler>();

// config IfileProfider
builder.Services.AddSingleton<IFileProvider>(new PhysicalFileProvider(
    Path.Combine(Directory.GetCurrentDirectory(), "wwwroot")));

builder.Services.AddLocalization();
builder.Services.AddMemoryCache();
builder.Services.AddExpressiveAnnotations();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddJsonLocalization();

// Register HttpContextAccessor and Interceptor BEFORE DbContext
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<OverRideSaveChangesInterceptor>();

builder.Services.AddInfrastractureService()
                .AddServiceDependencies()
                .AddMapsterConfig();

// Hangfire
builder.Services.AddHangfire(config =>
    config.SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
          .UseSimpleAssemblyNameTypeSerializer()
          .UseRecommendedSerializerSettings()
          .UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection"), new SqlServerStorageOptions
          {
              CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
              SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
              QueuePollInterval = TimeSpan.Zero,
              UseRecommendedIsolationLevel = true,
              DisableGlobalLocks = true
          }));
builder.Services.AddHangfireServer();
builder.Services.AddScoped<AppointmentJobService>();
builder.Services.AddScoped<ClinicBookingForceWorker>();

builder.Services.AddDbContext<ApplicationDbContext>((sp, options) =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));

    options.AddInterceptors(
        sp.GetRequiredService<OverRideSaveChangesInterceptor>()
    );
});

builder.Services.AddLocalIdentity(builder.Configuration);


builder.Services.AddMvc();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseMiddleware<RequestLogger>();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    SuppressDiagnosticsCallback = _ => false
});
if (!app.Environment.IsDevelopment())
{
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseRequestLocalization(Localization.localizationOptions());

app.UseHttpsRedirection();
app.MapStaticAssets();
if (app.Environment.IsDevelopment())
    await app.DefaultDataSeedingAsync();

app.UseRouting();

app.UseRequestCulture();

app.UseAuthentication();
app.UseAuthorization();

// Hangfire Dashboard
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = [new Hangfire.Dashboard.LocalRequestsOnlyAuthorizationFilter()]
});

// Reconcile expired bookings every five minutes without changing cash records.
RecurringJob.AddOrUpdate<AppointmentJobService>(
    "mark-expired-appointments-noshow",
    job => job.MarkExpiredAppointmentsNoShowAsync(),
    "*/5 * * * *");

RecurringJob.AddOrUpdate<ClinicBookingForceWorker>(
    "process-clinic-booking-changes",
    worker => worker.RunAsync(CancellationToken.None),
    Cron.Minutely);


app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<AppointmentHub>("/appointmentHub");


app.Run();
