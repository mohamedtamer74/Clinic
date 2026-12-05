using System.Security.Cryptography;
using System.Text;
using System.Data;
using Clinic.Application.Services;
using Microsoft.Data.SqlClient;

namespace Clinic.Infrastructure.DataConfig;

public sealed class ClinicOnboarding(ApplicationDbContext db, IClinicDataScope scope, UserManager<User> users, TimeProvider time)
    : IClinicOnboarding
{
    private DateTime UtcNow => time.GetUtcNow().UtcDateTime;

    public async Task<bool> SubmitAsync(ClinicApplicant applicant, int? planRevisionId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var published = ClinicPlanCatalog.PublishedRevisions(db);
        var valid = planRevisionId is int revisionId
            ? await published.AnyAsync(revision => revision.Id == revisionId, cancellationToken)
            : !await published.AnyAsync(cancellationToken);
        if (!valid)
            return false;

        db.ClinicCreationRequests.Add(new ClinicCreationRequest
        {
            ClinicName = applicant.ClinicName.Trim(),
            OwnerName = applicant.OwnerName.Trim(),
            OwnerEmail = applicant.OwnerEmail.Trim(),
            OwnerPhone = applicant.OwnerPhone?.Trim(),
            SubmittedAtUtc = UtcNow,
            RequestedPlanRevisionId = planRevisionId
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<ClinicOnboardingDashboard> GetDashboardAsync(int requestsPage, int clinicsPage, CancellationToken cancellationToken)
    {
        var requests = await RequestItems(db.ClinicCreationRequests.AsNoTracking()
            .OrderBy(request => request.ApprovedAtUtc.HasValue)
            .ThenByDescending(request => request.SubmittedAtUtc).ThenByDescending(request => request.Id)
            .Skip((requestsPage - 1) * 25).Take(26)).ToListAsync(cancellationToken);
        var clinics = await (
            from clinic in db.ClinicTenants.AsNoTracking()
            where clinic.Id != ClinicTenant.LegacyClinicId
            join invitation in db.ClinicOwnerInvitations.AsNoTracking() on clinic.Id equals invitation.ClinicId into invitations
            from invitation in invitations.DefaultIfEmpty()
            orderby clinic.Name, clinic.Id
            select new PlatformClinicItem(clinic.Id, clinic.Name, clinic.Slug,
                invitation == null ? null : invitation.ExpiresAtUtc, invitation == null ? null : invitation.ActivatedAtUtc))
            .Skip((clinicsPage - 1) * 25).Take(26).ToListAsync(cancellationToken);
        return new(requests, clinics);
    }

    public Task<ClinicRequestItem?> GetRequestAsync(int id, CancellationToken cancellationToken) =>
        RequestItems(db.ClinicCreationRequests.AsNoTracking().Where(request => request.Id == id))
            .SingleOrDefaultAsync(cancellationToken);

    private static IQueryable<ClinicRequestItem> RequestItems(IQueryable<ClinicCreationRequest> requests) =>
        requests.Select(request => new ClinicRequestItem(request.Id,
            new ClinicApplicant(request.ClinicName, request.OwnerName, request.OwnerEmail, request.OwnerPhone), request.SubmittedAtUtc,
            request.ApprovedClinic == null ? null : request.ApprovedClinic.Slug,
            request.RequestedPlanRevision == null ? null : new ClinicRequestedPlan(request.RequestedPlanRevision.Name,
                request.RequestedPlanRevision.Price, request.RequestedPlanRevision.Period, request.RequestedPlanRevision.Revision)));

    public Task<ClinicInvitationResult> CreateAsync(ClinicApplicant applicant, string slug, int actorId, CancellationToken cancellationToken) =>
        ProvisionAsync(applicant, slug, actorId, request: null, cancellationToken);

    public async Task<ClinicInvitationResult> ApproveAsync(int requestId, string slug, int actorId, CancellationToken cancellationToken)
    {
        var request = await db.ClinicCreationRequests.SingleOrDefaultAsync(request => request.Id == requestId, cancellationToken);
        if (request is null || request.ApprovedClinicId.HasValue)
            return new(Error: "ClinicRequestNotPending");

        return await ProvisionAsync(new(request.ClinicName, request.OwnerName, request.OwnerEmail, request.OwnerPhone),
            slug, actorId, request, cancellationToken);
    }

    private async Task<ClinicInvitationResult> ProvisionAsync(ClinicApplicant applicant, string slug, int actorId,
        ClinicCreationRequest? request, CancellationToken cancellationToken)
    {
        slug = slug.Trim().ToLowerInvariant();
        if (!ClinicTenant.IsValidSlug(slug))
            return new(Error: "ClinicSlugInvalid");

        if (await db.ClinicTenants.AnyAsync(clinic => clinic.Slug == slug, cancellationToken))
            return new(Error: "ClinicSlugTaken");

        var clinic = new ClinicTenant { Name = applicant.ClinicName.Trim(), Slug = slug };
        var invitation = new ClinicOwnerInvitation
        {
            Clinic = clinic,
            OwnerName = applicant.OwnerName.Trim(),
            OwnerEmail = applicant.OwnerEmail.Trim(),
            OwnerPhone = applicant.OwnerPhone?.Trim()
        };
        if (request is not null)
        {
            request.ApprovedClinic = clinic;
            request.ApprovedByUserId = actorId;
            request.ApprovedAtUtc = UtcNow;
        }
        db.ClinicOwnerInvitations.Add(invitation);
        return await IssueAsync(invitation, clinic.Slug, actorId, cancellationToken);
    }

    public async Task<ClinicInvitationResult> ReissueAsync(int clinicId, int actorId, CancellationToken cancellationToken)
    {
        var invitation = await db.ClinicOwnerInvitations.Include(invitation => invitation.Clinic)
            .SingleOrDefaultAsync(invitation => invitation.ClinicId == clinicId && invitation.ActivatedAtUtc == null, cancellationToken);
        return invitation is null
            ? new(Error: "ClinicInvitationUnavailable")
            : await IssueAsync(invitation, invitation.Clinic.Slug, actorId, cancellationToken);
    }

    private async Task<ClinicInvitationResult> IssueAsync(ClinicOwnerInvitation invitation, string slug, int actorId, CancellationToken cancellationToken)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        invitation.TokenHash = HashToken(token);
        invitation.ExpiresAtUtc = UtcNow.AddHours(48);
        invitation.IssuedByUserId = actorId;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(Error: "WorkflowChanged");
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return new(Error: "ClinicSlugTaken");
        }

        return new(slug, token, invitation.ExpiresAtUtc);
    }

    public async Task<ClinicActivationResult> ActivateAsync(string token, string password, CancellationToken cancellationToken)
    {
        var clinicId = scope.ClinicId.GetValueOrDefault();
        if (clinicId <= ClinicTenant.LegacyClinicId || token.Length != 64 || !token.All(Uri.IsHexDigit))
            return InvalidInvitation();

        var hash = HashToken(token.ToUpperInvariant());
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = UtcNow;
        var invitation = await db.ClinicOwnerInvitations.SingleOrDefaultAsync(invitation =>
            invitation.ClinicId == clinicId && invitation.TokenHash == hash
            && invitation.ActivatedAtUtc == null && invitation.ExpiresAtUtc > now, cancellationToken);
        if (invitation is null)
            return InvalidInvitation();

        invitation.ActivatedAtUtc = now;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return InvalidInvitation();
        }

        var user = new User
        {
            UserName = "Admin", Name = invitation.OwnerName, Email = invitation.OwnerEmail,
            PhoneNumber = invitation.OwnerPhone, ClinicId = clinicId
        };
        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
            return new(false, created.Errors.Select(error => error.Code).ToArray());

        var assigned = await users.AddToRoleAsync(user, AppRoles.Admin);
        if (!assigned.Succeeded)
            return new(false, ["ClinicActivationFailed"]);

        await transaction.CommitAsync(cancellationToken);
        return new(true, []);
    }

    private static ClinicActivationResult InvalidInvitation() => new(false, ["ClinicInvitationUnavailable"]);

    private static string HashToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(token)));
}
