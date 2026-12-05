namespace Clinic.Application.Services;

public interface IClinicOnboarding
{
    Task<bool> SubmitAsync(ClinicApplicant applicant, int? planRevisionId, CancellationToken cancellationToken);
    Task<ClinicOnboardingDashboard> GetDashboardAsync(int requestsPage, int clinicsPage, CancellationToken cancellationToken);
    Task<ClinicRequestItem?> GetRequestAsync(int id, CancellationToken cancellationToken);
    Task<ClinicInvitationResult> CreateAsync(ClinicApplicant applicant, string slug, int actorId, CancellationToken cancellationToken);
    Task<ClinicInvitationResult> ApproveAsync(int requestId, string slug, int actorId, CancellationToken cancellationToken);
    Task<ClinicInvitationResult> ReissueAsync(int clinicId, int actorId, CancellationToken cancellationToken);
    Task<ClinicActivationResult> ActivateAsync(string token, string password, CancellationToken cancellationToken);
}

public sealed record ClinicApplicant(string ClinicName, string OwnerName, string OwnerEmail, string? OwnerPhone);
public sealed record ClinicRequestedPlan(string Name, decimal Price, Clinic.Domain.Enums.ClinicPlanPeriod Period, int Revision);
public sealed record ClinicRequestItem(int Id, ClinicApplicant Applicant, DateTime SubmittedAtUtc, string? ApprovedSlug, ClinicRequestedPlan? Plan);
public sealed record PlatformClinicItem(int Id, string Name, string Slug, DateTime? InvitationExpiresAtUtc, DateTime? ActivatedAtUtc);
public sealed record ClinicOnboardingDashboard(IReadOnlyList<ClinicRequestItem> Requests, IReadOnlyList<PlatformClinicItem> Clinics);
public sealed record ClinicInvitationResult(string? Slug = null, string? Token = null, DateTime? ExpiresAtUtc = null, string? Error = null);
public sealed record ClinicActivationResult(bool Succeeded, IReadOnlyList<string> Errors);
