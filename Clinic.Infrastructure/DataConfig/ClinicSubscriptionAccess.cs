using Clinic.Application.Services;
using Clinic.Domain.Enums;
using System.Globalization;

namespace Clinic.Infrastructure.DataConfig;

public sealed class ClinicSubscriptionAccess(ApplicationDbContext db, IClinicDataScope scope) : IClinicSubscriptionAccess
{
    private Task<SubscriptionTerms?>? _terms;

    public async Task<ClinicModuleAccess> GetAsync(ClinicPlanModule module, CancellationToken cancellationToken = default)
    {
        if (scope.ClinicId == ClinicTenant.LegacyClinicId)
            return ClinicModuleAccess.Full;
        var terms = await GetTermsAsync(cancellationToken);
        if (terms is null || terms.State == ClinicSubscriptionState.Scheduled || !terms.Modules.HasFlag(module))
            return ClinicModuleAccess.None;

        return terms.State == ClinicSubscriptionState.Expired ? ClinicModuleAccess.ReadOnly : ClinicModuleAccess.Full;
    }

    public async Task<ClinicSubscriptionStatus?> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var terms = await GetTermsAsync(cancellationToken);
        if (terms is null)
            return null;

        var useEnglish = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" &&
            !string.IsNullOrWhiteSpace(terms.EnglishName);
        return new(useEnglish ? terms.EnglishName! : terms.Name, terms.StartsOn, terms.EndsOnExclusive, terms.State);
    }

    private Task<SubscriptionTerms?> GetTermsAsync(CancellationToken cancellationToken) =>
        scope.ClinicId is > ClinicTenant.LegacyClinicId
            ? _terms ??= LoadAsync(scope.ClinicId.Value, cancellationToken)
            : Task.FromResult<SubscriptionTerms?>(null);

    private Task<SubscriptionTerms?> LoadAsync(int id, CancellationToken cancellationToken) =>
        db.ClinicSubscriptions.AsNoTracking().Where(subscription => subscription.ClinicId == id)
            .Select(subscription => new SubscriptionTerms(subscription.StartsOn, subscription.EndsOnExclusive,
                subscription.PlanRevision.GraceDays, subscription.PlanRevision.Modules,
                subscription.PlanRevision.Name, subscription.PlanRevision.EnglishName))
            .SingleOrDefaultAsync(cancellationToken);

    private sealed record SubscriptionTerms(DateOnly StartsOn, DateOnly EndsOnExclusive, int GraceDays,
        ClinicPlanModule Modules, string Name, string? EnglishName)
    {
        public DateOnly GraceEndsOnExclusive => EndsOnExclusive.AddDays(GraceDays);

        public ClinicSubscriptionState State
        {
            get
            {
                var today = ClinicBookingCalendar.Today;
                if (today < StartsOn)
                    return ClinicSubscriptionState.Scheduled;
                if (today < EndsOnExclusive)
                    return ClinicSubscriptionState.Active;
                return today < GraceEndsOnExclusive ? ClinicSubscriptionState.Grace : ClinicSubscriptionState.Expired;
            }
        }
    }
}
