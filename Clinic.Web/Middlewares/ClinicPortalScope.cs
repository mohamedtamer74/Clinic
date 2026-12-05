using Clinic.Application.Services;

namespace Clinic.Web.Middlewares;

public sealed class ClinicPortalScope(IConfiguration configuration) : IClinicDataScope
{
    public const string ClinicClaim = "clinic_scope";
    public const string PlatformClaimValue = "platform";
    public bool Enabled { get; } = configuration.GetValue<bool>("Tenancy:Enabled");
    public ClinicTenant? Clinic { get; private set; }
    public bool IsPlatform { get; private set; }
    public PathString PortalPath { get; private set; }
    public PathString ApplicationPath { get; internal set; }
    public int? ClinicId => !Enabled ? ClinicTenant.LegacyClinicId : IsPlatform ? null : Clinic?.Id ?? 0;
    public string ClaimValue => IsPlatform ? PlatformClaimValue : ClinicId.GetValueOrDefault().ToString(System.Globalization.CultureInfo.InvariantCulture);
    public PathString LoginPath => PortalPath.Add("/login");

    internal void SelectClinic(ClinicTenant clinic, PathString path = default)
    {
        Clinic = clinic;
        PortalPath = path;
    }

    internal void SelectPlatform(PathString path = default)
    {
        IsPlatform = true;
        PortalPath = path;
    }
}
