using System.Text.RegularExpressions;

namespace WpfFactory.Sample.Domain.Customers.V1;

public sealed record CustomerCode
{
    private static readonly Regex Pattern = new(@"^CLI-\d{8}$", RegexOptions.Compiled);

    private CustomerCode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static CustomerCode Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Customer code is required.", nameof(value));
        }

        var normalized = value.Trim().ToUpperInvariant();
        if (!Pattern.IsMatch(normalized))
        {
            throw new ArgumentException("Customer code format is invalid.", nameof(value));
        }

        return new CustomerCode(normalized);
    }

    public override string ToString() => Value;
}
