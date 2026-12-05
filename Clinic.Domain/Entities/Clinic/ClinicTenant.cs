using System.Text.RegularExpressions;

namespace Clinic.Domain.Entities;

public sealed class ClinicTenant
{
    public const int LegacyClinicId = 1;
    public const string LegacySlug = "legacy";
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Slug { get; set; } = null!;

    public const string SlugPattern = @"[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?";

    public static bool IsValidSlug(string slug) =>
        slug != LegacySlug && Regex.IsMatch(slug, @"\A" + SlugPattern + @"\z");
}
