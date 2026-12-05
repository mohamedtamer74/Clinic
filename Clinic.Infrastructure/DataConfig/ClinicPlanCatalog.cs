using Clinic.Application.Services;
using Microsoft.Data.SqlClient;

namespace Clinic.Infrastructure.DataConfig;

public sealed class ClinicPlanCatalog(ApplicationDbContext db) : IClinicPlanCatalog
{
    internal static IQueryable<ClinicSubscriptionPlanRevision> PublishedRevisions(ApplicationDbContext db) =>
        CurrentRevisions(db).Where(revision => revision.Plan.IsPublic);

    private static IQueryable<ClinicSubscriptionPlanRevision> CurrentRevisions(ApplicationDbContext db) =>
        db.ClinicSubscriptionPlanRevisions.AsNoTracking().Where(revision => revision.Revision == revision.Plan.CurrentRevision);

    public async Task<IReadOnlyList<ClinicPlanOffer>> GetPublicAsync(CancellationToken cancellationToken) =>
        await PublishedRevisions(db).OrderBy(revision => revision.Period).ThenBy(revision => revision.Price)
            .ThenBy(revision => revision.PlanId)
            .Select(revision => new ClinicPlanOffer(revision.Id, revision.Name, revision.Description, revision.Price,
                revision.Period, revision.Modules, revision.EnglishName, revision.EnglishDescription)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ClinicPlanItem>> GetAllAsync(CancellationToken cancellationToken) =>
        await ToItems(CurrentRevisions(db).OrderByDescending(revision => revision.Plan.IsPublic)
            .ThenBy(revision => revision.Name).ThenBy(revision => revision.PlanId)).ToListAsync(cancellationToken);

    public Task<ClinicPlanItem?> FindAsync(int id, CancellationToken cancellationToken) =>
        ToItems(CurrentRevisions(db).Where(revision => revision.PlanId == id)).SingleOrDefaultAsync(cancellationToken);

    private static IQueryable<ClinicPlanItem> ToItems(IQueryable<ClinicSubscriptionPlanRevision> revisions) =>
        revisions.Select(revision => new ClinicPlanItem(revision.PlanId,
            new ClinicPlanOffer(revision.Id, revision.Name, revision.Description, revision.Price,
                revision.Period, revision.Modules, revision.EnglishName, revision.EnglishDescription),
            revision.Revision, revision.GraceDays, revision.Plan.IsPublic, revision.Plan.Version));

    public async Task<ClinicPlanSaveResult> SaveAsync(int? id, byte[]? version, ClinicPlanTerms terms, CancellationToken cancellationToken)
    {
        ClinicSubscriptionPlan plan;
        if (id.HasValue)
        {
            var existing = await db.ClinicSubscriptionPlans.FindAsync([id.Value], cancellationToken);
            if (existing is null)
                return ClinicPlanSaveResult.NotFound;
            if (version is null || !existing.Version.SequenceEqual(version))
                return ClinicPlanSaveResult.Conflict;
            plan = existing;
            var current = await db.ClinicSubscriptionPlanRevisions.AsNoTracking()
                .SingleAsync(revision => revision.PlanId == plan.Id && revision.Revision == plan.CurrentRevision, cancellationToken);
            if (ToTerms(current) == terms)
                return ClinicPlanSaveResult.Saved;
        }
        else
        {
            plan = new ClinicSubscriptionPlan();
        }

        plan.CurrentRevision++;
        db.ClinicSubscriptionPlanRevisions.Add(new ClinicSubscriptionPlanRevision
        {
            Plan = plan,
            Revision = plan.CurrentRevision,
            Name = terms.Name,
            Description = terms.Description,
            EnglishName = terms.EnglishName,
            EnglishDescription = terms.EnglishDescription,
            Price = terms.Price,
            Period = terms.Period,
            Modules = terms.Modules,
            GraceDays = terms.GraceDays
        });
        return await SaveChangesAsync(cancellationToken);
    }

    public async Task<ClinicPlanSaveResult> SetVisibilityAsync(int id, byte[] version, bool isPublic, CancellationToken cancellationToken)
    {
        var plan = await db.ClinicSubscriptionPlans.FindAsync([id], cancellationToken);
        if (plan is null)
            return ClinicPlanSaveResult.NotFound;
        if (!plan.Version.SequenceEqual(version))
            return ClinicPlanSaveResult.Conflict;

        plan.IsPublic = isPublic;
        return await SaveChangesAsync(cancellationToken);
    }

    private async Task<ClinicPlanSaveResult> SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return ClinicPlanSaveResult.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            return ClinicPlanSaveResult.Conflict;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return ClinicPlanSaveResult.Conflict;
        }
    }

    private static ClinicPlanTerms ToTerms(ClinicSubscriptionPlanRevision revision) =>
        new(revision.Name, revision.Description, revision.Price, revision.Period, revision.Modules, revision.GraceDays,
            revision.EnglishName, revision.EnglishDescription);
}
