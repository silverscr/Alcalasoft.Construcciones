using System.Text.RegularExpressions;

namespace WpfFactory.Sample.Domain.Customers.V1;

public sealed record PostalAddress
{
    private static readonly Regex PostalCodePattern = new(@"^\d{5}$", RegexOptions.Compiled);

    private PostalAddress(
        string line1,
        string? line2,
        string postalCode,
        string city,
        string province,
        string countryCode)
    {
        Line1 = line1;
        Line2 = line2;
        PostalCode = postalCode;
        City = city;
        Province = province;
        CountryCode = countryCode;
    }

    public string Line1 { get; }
    public string? Line2 { get; }
    public string PostalCode { get; }
    public string City { get; }
    public string Province { get; }
    public string CountryCode { get; }

    public static PostalAddress Create(
        string? line1,
        string? line2,
        string? postalCode,
        string? city,
        string? province,
        string? countryCode = "ES")
    {
        var normalizedLine1 = Required(line1, nameof(line1), maxLength: 200);
        var normalizedLine2 = Optional(line2, maxLength: 200);
        var normalizedPostalCode = Required(postalCode, nameof(postalCode), maxLength: 5);
        var normalizedCity = Required(city, nameof(city), maxLength: 120);
        var normalizedProvince = Required(province, nameof(province), maxLength: 120);
        var normalizedCountryCode = Required(countryCode, nameof(countryCode), maxLength: 2).ToUpperInvariant();

        if (!PostalCodePattern.IsMatch(normalizedPostalCode))
        {
            throw new ArgumentException("Postal code format is invalid.", nameof(postalCode));
        }

        if (normalizedCountryCode.Length != 2 || normalizedCountryCode.Any(ch => !char.IsLetter(ch)))
        {
            throw new ArgumentException("Country code format is invalid.", nameof(countryCode));
        }

        return new PostalAddress(
            normalizedLine1,
            normalizedLine2,
            normalizedPostalCode,
            normalizedCity,
            normalizedProvince,
            normalizedCountryCode);
    }

    private static string Required(string? value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", paramName);
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException("Value is too long.", paramName);
        }

        return normalized;
    }

    private static string? Optional(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException("Value is too long.", nameof(value));
        }

        return normalized;
    }
}
