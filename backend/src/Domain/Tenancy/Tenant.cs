namespace MultiTenantCommerce.Domain.Tenancy;

public sealed class Tenant
{
    public Tenant(string name, string slug, string currencyCode, bool isActive)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyCode);

        var normalizedSlug = slug.Trim().ToLowerInvariant();
        if (normalizedSlug[0] == '-' ||
            normalizedSlug[^1] == '-' ||
            normalizedSlug.Any(character =>
                !char.IsAsciiLetterLower(character) && !char.IsAsciiDigit(character) && character != '-'))
        {
            throw new ArgumentException(
                "A store slug must use letters, digits, or hyphens, and cannot start or end with a hyphen.",
                nameof(slug));
        }

        var normalizedCurrencyCode = currencyCode.Trim().ToUpperInvariant();
        if (normalizedCurrencyCode.Length != 3 ||
            normalizedCurrencyCode.Any(character => !char.IsAsciiLetterUpper(character)))
        {
            throw new ArgumentException("A currency code must contain three letters.", nameof(currencyCode));
        }

        Name = name.Trim();
        Slug = normalizedSlug;
        CurrencyCode = normalizedCurrencyCode;
        IsActive = isActive;
    }

    public int Id { get; private set; }
    public string Name { get; private set; }
    public string Slug { get; private set; }
    public string CurrencyCode { get; private set; }
    public bool IsActive { get; private set; }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
