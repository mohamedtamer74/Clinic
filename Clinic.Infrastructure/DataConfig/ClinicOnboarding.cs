using System.Security.Cryptography;
using System.Text;
using System.Data;
using Clinic.Application.Services;
using Clinic.Domain.Enums;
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

    public async Task<PlatformOverview> GetOverviewAsync(int days, CancellationToken cancellationToken)
    {
        var today = ClinicBookingCalendar.Today;
        var through = today.AddDays(30);
        var start = UtcNow.Date.AddDays(1 - days);
        var end = start.AddDays(days);
        var requests = db.ClinicCreationRequests.AsNoTracking();
        var pending = await requests.CountAsync(row => row.ApprovedAtUtc == null, cancellationToken);
        var awaiting = await db.ClinicOwnerInvitations.CountAsync(row => row.ActivatedAtUtc == null, cancellationToken);
        var subscriptions = db.ClinicSubscriptions.AsNoTracking().Where(row => row.ClinicId != ClinicTenant.LegacyClinicId);
        var active = await subscriptions.CountAsync(row => row.StartsOn <= today && row.EndsOnExclusive > today, cancellationToken);
        var soon = subscriptions.Where(row => row.StartsOn <= today && row.EndsOnExclusive > today && row.EndsOnExclusive <= through);
        var ending = await soon.CountAsync(cancellationToken);
        var reminders = await subscriptions
            .Where(row => row.StartsOn <= today && row.EndsOnExclusive <= through &&
                (row.EndsOnExclusive > today || EF.Functions.DateDiffDay(row.EndsOnExclusive, today) < row.PlanRevision.GraceDays))
            .OrderBy(row => row.EndsOnExclusive).ThenBy(row => row.ClinicId).Take(8)
            .Select(row => new PlatformSubscriptionReminder(row.Clinic.Name, row.Clinic.Slug, row.PlanRevision.Name,
                row.EndsOnExclusive, row.PlanRevision.GraceDays)).ToListAsync(cancellationToken);
        var submitted = await requests.Where(row => row.SubmittedAtUtc >= start && row.SubmittedAtUtc < end)
            .GroupBy(row => row.SubmittedAtUtc.Date).ToDictionaryAsync(group => group.Key, group => group.Count(), cancellationToken);
        var approved = await requests.Where(row => row.ApprovedAtUtc >= start && row.ApprovedAtUtc < end)
            .GroupBy(row => row.ApprovedAtUtc!.Value.Date).ToDictionaryAsync(group => group.Key, group => group.Count(), cancellationToken);
        var trend = new List<PlatformTrendPoint>();
        for (var offset = 0; offset < days; offset += 7)
        {
            var dates = Enumerable.Range(offset, Math.Min(7, days - offset)).Select(day => start.AddDays(day));
            trend.Add(new(DateOnly.FromDateTime(start.AddDays(offset)), dates.Sum(date => submitted.GetValueOrDefault(date)),
                dates.Sum(date => approved.GetValueOrDefault(date))));
        }
        return new(pending, awaiting, active, ending, trend, reminders);
    }

    public async Task<PlatformPage<ClinicRequestItem>> ListRequestsAsync(PlatformTableQuery filters, CancellationToken cancellationToken)
    {
        var query = db.ClinicCreationRequests.AsNoTracking();
        var total = await query.CountAsync(cancellationToken);
        if (filters.Status == "pending")
            query = query.Where(row => row.ApprovedAtUtc == null);
        if (!string.IsNullOrEmpty(filters.Search))
        {
            var search = filters.Search;
            query = query.Where(row => row.ClinicName.Contains(search) || row.OwnerName.Contains(search) ||
                row.OwnerEmail.Contains(search) || (row.OwnerPhone != null && row.OwnerPhone.Contains(search)));
        }
        var filtered = await query.CountAsync(cancellationToken);
        var sorted = filters.SortColumn switch
        {
            "ClinicName" => filters.Descending ? query.OrderByDescending(row => row.ClinicName) : query.OrderBy(row => row.ClinicName),
            "OwnerName" => filters.Descending ? query.OrderByDescending(row => row.OwnerName) : query.OrderBy(row => row.OwnerName),
            _ => query.OrderBy(row => row.ApprovedAtUtc.HasValue).ThenByDescending(row => row.SubmittedAtUtc)
        };
        var items = await RequestItems(sorted.ThenByDescending(row => row.Id).Skip(filters.Skip).Take(filters.Take))
            .ToListAsync(cancellationToken);
        return new(items, total, filtered);
    }

    public async Task<PlatformPage<PlatformClinicItem>> ListClinicsAsync(PlatformTableQuery filters, CancellationToken cancellationToken)
    {
        var query = db.ClinicTenants.AsNoTracking().Where(clinic => clinic.Id != ClinicTenant.LegacyClinicId);
        var total = await query.CountAsync(cancellationToken);
        var today = ClinicBookingCalendar.Today;
        var through = today.AddDays(30);
        query = filters.Status switch
        {
            "awaiting" => query.Where(row => db.ClinicOwnerInvitations.Any(invitation => invitation.ClinicId == row.Id && invitation.ActivatedAtUtc == null)),
            "active" => query.Where(row => db.ClinicSubscriptions.Any(subscription => subscription.ClinicId == row.Id &&
                subscription.StartsOn <= today && subscription.EndsOnExclusive > today)),
            "ending" => query.Where(row => db.ClinicSubscriptions.Any(subscription => subscription.ClinicId == row.Id &&
                subscription.StartsOn <= today && subscription.EndsOnExclusive > today && subscription.EndsOnExclusive <= through)),
            _ => query
        };
        if (!string.IsNullOrEmpty(filters.Search))
        {
            var search = filters.Search;
            query = query.Where(row => row.Name.Contains(search) || row.Slug.Contains(search));
        }
        var filtered = await query.CountAsync(cancellationToken);
        var sorted = filters.SortColumn == "Slug"
            ? (filters.Descending ? query.OrderByDescending(row => row.Slug) : query.OrderBy(row => row.Slug))
            : (filters.Descending ? query.OrderByDescending(row => row.Name) : query.OrderBy(row => row.Name));
        var items = await (
            from clinic in sorted.ThenBy(row => row.Id).Skip(filters.Skip).Take(filters.Take)
            join invitation in db.ClinicOwnerInvitations.AsNoTracking() on clinic.Id equals invitation.ClinicId into invitations
            from invitation in invitations.DefaultIfEmpty()
            join subscription in db.ClinicSubscriptions.AsNoTracking() on clinic.Id equals subscription.ClinicId into subscriptions
            from subscription in subscriptions.DefaultIfEmpty()
            select new PlatformClinicItem(clinic.Id, clinic.Name, clinic.Slug,
                invitation == null ? null : invitation.ExpiresAtUtc, invitation == null ? null : invitation.ActivatedAtUtc,
                subscription == null ? null : subscription.PlanRevision.Name,
                subscription == null ? null : subscription.StartsOn, subscription == null ? null : subscription.EndsOnExclusive,
                subscription == null ? null : subscription.PlanRevision.GraceDays,
                subscription == null ? null : subscription.PlanRevision.Period)).ToListAsync(cancellationToken);
        return new(items, total, filtered);
    }

    public Task<ClinicRequestItem?> GetRequestAsync(int id, CancellationToken cancellationToken) =>
        RequestItems(db.ClinicCreationRequests.AsNoTracking().Where(request => request.Id == id))
            .SingleOrDefaultAsync(cancellationToken);

    private static IQueryable<ClinicRequestItem> RequestItems(IQueryable<ClinicCreationRequest> requests) =>
        requests.Select(request => new ClinicRequestItem(request.Id,
            new ClinicApplicant(request.ClinicName, request.OwnerName, request.OwnerEmail, request.OwnerPhone), request.SubmittedAtUtc,
            request.ApprovedClinic == null ? null : request.ApprovedClinic.Slug,
            request.RequestedPlanRevision == null ? null : new ClinicRequestedPlan(request.RequestedPlanRevision.Id, request.RequestedPlanRevision.Name,
                request.RequestedPlanRevision.Price, request.RequestedPlanRevision.Period, request.RequestedPlanRevision.Revision)));

    public Task<ClinicInvitationResult> CreateAsync(ClinicApplicant applicant, string slug, int actorId,
        ClinicSubscriptionSelection selection, CancellationToken cancellationToken) =>
        ProvisionAsync(applicant, slug, actorId, selection, request: null, cancellationToken);

    public async Task<ClinicInvitationResult> ApproveAsync(int requestId, string slug, int actorId,
        ClinicSubscriptionSelection selection, CancellationToken cancellationToken)
    {
        var request = await db.ClinicCreationRequests.SingleOrDefaultAsync(request => request.Id == requestId, cancellationToken);
        if (request is null || request.ApprovedClinicId.HasValue)
            return new(Error: "ClinicRequestNotPending");

        return await ProvisionAsync(new(request.ClinicName, request.OwnerName, request.OwnerEmail, request.OwnerPhone),
            slug, actorId, selection, request, cancellationToken);
    }

    private async Task<ClinicInvitationResult> ProvisionAsync(ClinicApplicant applicant, string slug, int actorId,
        ClinicSubscriptionSelection selection, ClinicCreationRequest? request, CancellationToken cancellationToken)
    {
        slug = slug.Trim().ToLowerInvariant();
        if (!ClinicTenant.IsValidSlug(slug))
            return new(Error: "ClinicSlugInvalid");

        if (await db.ClinicTenants.AnyAsync(clinic => clinic.Slug == slug, cancellationToken))
            return new(Error: "ClinicSlugTaken");

        var clinic = new ClinicTenant { Name = applicant.ClinicName.Trim(), Slug = slug };
        if (selection.RevisionId.HasValue)
        {
            var error = await AddSubscriptionAsync(clinic, actorId, selection, cancellationToken);
            if (error is not null)
                return new(Error: error);
        }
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

    public async Task<string?> AssignSubscriptionAsync(int clinicId, int actorId,
        ClinicSubscriptionSelection selection, CancellationToken cancellationToken)
    {
        var clinic = await db.ClinicTenants.SingleOrDefaultAsync(c => c.Id == clinicId && c.Id != ClinicTenant.LegacyClinicId, cancellationToken);
        if (clinic is null)
            return "ClinicSubscriptionInvalid";
        if (await db.ClinicSubscriptions.AnyAsync(subscription => subscription.ClinicId == clinicId, cancellationToken))
            return "ClinicSubscriptionExists";

        var error = await AddSubscriptionAsync(clinic, actorId, selection, cancellationToken);
        if (error is not null)
            return error;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return "ClinicSubscriptionExists";
        }
    }

    private async Task<string?> AddSubscriptionAsync(ClinicTenant clinic, int actorId,
        ClinicSubscriptionSelection selection, CancellationToken cancellationToken)
    {
        if (selection is not { RevisionId: int revisionId, StartsOn: DateOnly start })
            return "ClinicSubscriptionInvalid";
        var revision = await db.ClinicSubscriptionPlanRevisions.AsNoTracking()
            .SingleOrDefaultAsync(revision => revision.Id == revisionId, cancellationToken);
        if (revision is null)
            return "ClinicSubscriptionInvalid";

        DateOnly end;
        try
        {
            end = start.AddMonths(revision.Period == ClinicPlanPeriod.Annual ? 12 : 1);
            _ = end.AddDays(revision.GraceDays);
        }
        catch (ArgumentOutOfRangeException)
        {
            return "ClinicSubscriptionInvalid";
        }

        db.ClinicSubscriptions.Add(new ClinicSubscription
        {
            Clinic = clinic, ApprovedByUserId = actorId, PlanRevisionId = revisionId,
            StartsOn = start, EndsOnExclusive = end
        });
        return null;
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
