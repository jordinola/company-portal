using System.ComponentModel.DataAnnotations;
using CompanyPortal.Domain.Companies;

namespace CompanyPortal.Application.Companies;

// Properties rather than a positional record: for constructor parameters, ASP.NET reports
// errors under the C# name ("WebsiteUrl") instead of the JSON name ("websiteUrl").
// No empty-string defaults: a missing field should fail [Required] only, not the length rule too.
public record CreateCompanyRequest
{
    [Required(ErrorMessage = "Company name is required.")]
    [StringLength(
        Company.NameMaxLength,
        MinimumLength = Company.NameMinLength,
        ErrorMessage = "Company name must be between 3 and 100 characters.")]
    public string Name
    {
        get;

        // Trimmed before validation, so the length rule counts what will be stored. Blank counts as missing.
        init => field = string.IsNullOrWhiteSpace(value) ? null! : value.Trim();
    } = null!;

    [Required(ErrorMessage = "Website URL is required.")]
    [StringLength(WebsiteAddress.MaxLength, ErrorMessage = "Website URL must be at most 2048 characters.")]
    public string WebsiteUrl { get; init; } = null!;
}
