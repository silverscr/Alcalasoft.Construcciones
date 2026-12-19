namespace WpfFactory.Sample.Domain.Customers.V1;

public sealed record PhoneNumber
{
    private PhoneNumber(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static PhoneNumber Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Phone number is required.", nameof(value));
        }

        var normalized = value.Trim();
        if (normalized.Count(ch => ch == '+') > 1 || (normalized.Contains('+') && normalized[0] != '+'))
        {
            throw new ArgumentException("Phone number format is invalid.", nameof(value));
        }

        if (normalized.Any(ch => !char.IsDigit(ch) && ch != '+' && ch != ' '))
        {
            throw new ArgumentException("Phone number format is invalid.", nameof(value));
        }

        var digitCount = normalized.Count(char.IsDigit);
        if (digitCount < 6 || digitCount > 20)
        {
            throw new ArgumentException("Phone number length is invalid.", nameof(value));
        }

        return new PhoneNumber(normalized);
    }

    public override string ToString() => Value;
}
