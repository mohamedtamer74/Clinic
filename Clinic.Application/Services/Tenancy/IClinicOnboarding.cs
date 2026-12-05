namespace Clinic.Application.Services;

public interface IClinicOnboarding
{
    Task<bool> SubmitAsync(ClinicApplicant applicant, int? planRevisionId, CancellationToken cancellationToken);
    Task<PlatformPage<ClinicRequestItem>> ListRequestsAsync(PlatformTableQuery filters, CancellationToken cancellationToken);
    Task<PlatformPage<PlatformClinicItem>> ListClinicsAsync(PlatformTableQuery filters, CancellationToken cancellationToken);
    Task<PlatformOverview> GetOverviewAsync(int days, CancellationToken cancellationToken);
    Task<ClinicRequestItem?> GetRequestAsync(int id, CancellationToken cancellationToken);
    Task<ClinicInvitationResult> CreateAsync(ClinicApplicant applicant, string slug, int actorId, ClinicSubscriptionSelection selection, CancellationToken cancellationToken);
    Task<ClinicInvitationResult> ApproveAsync(int requestId, string slug, int actorId, ClinicSubscriptionSelection selection, CancellationToken cancellationToken);
    Task<string?> AssignSubscriptionAsync(int clinicId, int actorId, ClinicSubscriptionSelection selection, CancellationToken cancellationToken);
    Task<ClinicInvitationResult> ReissueAsync(int clinicId, int actorId, CancellationToken cancellationToken);
    Task<ClinicActivationResult> ActivateAsync(string token, string password, CancellationToken cancellationToken);
}

public sealed record ClinicApplicant(string ClinicName, string OwnerName, string OwnerEmail, string? OwnerPhone);
public sealed record ClinicSubscriptionSelection(int? RevisionId, DateOnly? StartsOn);
public sealed record ClinicRequestedPlan(int Id, string Name, decimal Price, Clinic.Domain.Enums.ClinicPlanPeriod Period, int Revision);
public sealed record ClinicRequestItem(int Id, ClinicApplicant Applicant, DateTime SubmittedAtUtc, string? ApprovedSlug, ClinicRequestedPlan? Plan);
public sealed record PlatformClinicItem(int Id, string Name, string Slug, DateTime? InvitationExpiresAtUtc,
    DateTime? ActivatedAtUtc, string? PlanName, DateOnly? StartsOn, DateOnly? EndsOnExclusive, int? GraceDays,
    Clinic.Domain.Enums.ClinicPlanPeriod? Period);
public sealed record PlatformTableQuery(int Skip, int Take, string? Search, string? SortColumn, bool Descending, string? Status);
public sealed record PlatformOverview(int Pending, int AwaitingActivation, int Active, int EndingSoon,
    IReadOnlyList<PlatformTrendPoint> Trend, IReadOnlyList<PlatformSubscriptionReminder> Reminders);
public sealed record PlatformTrendPoint(DateOnly Start, int Submitted, int Approved);
public sealed record PlatformSubscriptionReminder(string ClinicName, string Slug, string PlanName, DateOnly EndsOn, int GraceDays);
public sealed record PlatformPage<T>(IReadOnlyList<T> Items, int Total, int Filtered);
public sealed record ClinicInvitationResult(string? Slug = null, string? Token = null, DateTime? ExpiresAtUtc = null, string? Error = null);
public sealed record ClinicActivationResult(bool Succeeded, IReadOnlyList<string> Errors);
