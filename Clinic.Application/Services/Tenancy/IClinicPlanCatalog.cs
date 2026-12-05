using Clinic.Domain.Enums;

namespace Clinic.Application.Services;

public interface IClinicPlanCatalog
{
    Task<IReadOnlyList<ClinicPlanOffer>> GetPublicAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<ClinicPlanItem>> GetAllAsync(CancellationToken cancellationToken);
    Task<ClinicPlanItem?> FindAsync(int id, CancellationToken cancellationToken);
    Task<ClinicPlanSaveResult> SaveAsync(int? id, byte[]? version, ClinicPlanTerms terms, CancellationToken cancellationToken);
    Task<ClinicPlanSaveResult> SetVisibilityAsync(int id, byte[] version, bool isPublic, CancellationToken cancellationToken);
}

public sealed record ClinicPlanOffer(int RevisionId, string Name, string? Description, decimal Price,
    ClinicPlanPeriod Period, ClinicPlanModule Modules, string? EnglishName, string? EnglishDescription)
{
    public string NameFor(string language) => language == "en" ? EnglishName ?? Name : Name;
    public string? DescriptionFor(string language) => language == "en" ? EnglishDescription ?? Description : Description;
}

public sealed record ClinicPlanItem(int Id, ClinicPlanOffer Offer, int Revision, int GraceDays, bool IsPublic, byte[] Version);

public sealed record ClinicPlanTerms(string Name, string? Description, decimal Price, ClinicPlanPeriod Period,
    ClinicPlanModule Modules, int GraceDays, string? EnglishName, string? EnglishDescription);

public enum ClinicPlanSaveResult { Saved, NotFound, Conflict }
