namespace CompanyPortal.Domain.Companies;

public sealed class Company
{
    public const int NameMinLength = 3;
    public const int NameMaxLength = 100;

    private Company(Guid id, string name, WebsiteAddress website, DateTimeOffset createdAt)
    {
        Id = id;
        Name = name;
        Website = website;
        CreatedAt = createdAt;
    }

    public Guid Id { get; }

    public string Name { get; }

    public WebsiteAddress Website { get; }

    public DateTimeOffset CreatedAt { get; }

    public static Company Create(string name, WebsiteAddress website, DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(website);

        var trimmed = name.Trim();
        if (trimmed.Length is < NameMinLength or > NameMaxLength)
        {
            throw new ArgumentException(
                $"Company name must be between {NameMinLength} and {NameMaxLength} characters.", nameof(name));
        }

        return new Company(Guid.CreateVersion7(), trimmed, website, createdAt);
    }
}
