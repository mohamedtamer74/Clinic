using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Clinic.Application.Services;

namespace Clinic.Web.Models;

public sealed class ClinicPlanFormViewModel
{
    public int? Id { get; set; }
    public byte[]? Version { get; set; }

    [Required(ErrorMessage = Errors.RequiredField), StringLength(100)]
    [Display(Name = "ClinicPlanName")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    [Display(Name = "ClinicPlanDescription")]
    public string? Description { get; set; }

    [StringLength(100)]
    [Display(Name = "ClinicPlanEnglishName")]
    public string? EnglishName { get; set; }

    [StringLength(300)]
    [Display(Name = "ClinicPlanEnglishDescription")]
    public string? EnglishDescription { get; set; }

    [Required(ErrorMessage = Errors.RequiredField)]
    [RegularExpression(@"[0-9٠-٩۰-۹]{1,8}([.,٫][0-9٠-٩۰-۹]{1,2})?", ErrorMessage = "ClinicPlanPriceInvalid")]
    [Display(Name = "ClinicPlanPrice")]
    public string Price { get; set; } = string.Empty;

    [EnumDataType(typeof(ClinicPlanPeriod), ErrorMessage = Errors.RequiredField)]
    [Display(Name = "ClinicPlanBilling")]
    public ClinicPlanPeriod Period { get; set; } = ClinicPlanPeriod.Monthly;

    [MinLength(1, ErrorMessage = "ClinicPlanModulesRequired")]
    public ClinicPlanModule[] Modules { get; set; } = [];

    [Range(0, 365, ErrorMessage = "ClinicPlanGraceInvalid")]
    [Display(Name = "ClinicPlanGrace")]
    public int GraceDays { get; set; }

    public ClinicPlanTerms ToTerms()
    {
        var invariantPrice = new string(Price.Select(character =>
            char.IsDigit(character) ? (char)('0' + (int)char.GetNumericValue(character)) : '.').ToArray());
        return new ClinicPlanTerms(Name.Trim(), Description?.Trim(), decimal.Parse(invariantPrice, CultureInfo.InvariantCulture),
            Period, Modules.Aggregate(ClinicPlanModule.None, (included, module) => included | module), GraceDays,
            string.IsNullOrWhiteSpace(EnglishName) ? null : EnglishName.Trim(),
            string.IsNullOrWhiteSpace(EnglishDescription) ? null : EnglishDescription.Trim());
    }
}

public sealed class PublicClinicRequestViewModel : ClinicRequestFormViewModel
{
    public int? PlanRevisionId { get; set; }
    public IReadOnlyList<ClinicPlanOffer> Offers { get; set; } = [];
    public ClinicPlanOffer? SelectedOffer => Offers.FirstOrDefault(offer => offer.RevisionId == PlanRevisionId);
}
