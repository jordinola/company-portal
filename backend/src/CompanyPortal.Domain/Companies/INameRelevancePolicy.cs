namespace CompanyPortal.Domain.Companies;

/// <summary>Decides whether a company name plausibly belongs to a website.</summary>
public interface INameRelevancePolicy
{
    bool IsRelevant(string name, WebsiteAddress website);
}
