namespace WpfFactory.Sample.Domain.Customers.V1;

public sealed record EmailAddress
{
    private EmailAddress(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static EmailAddress Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Email is required.", nameof(value));
        }

        var normalized = value.Trim();
        var atIndex = normalized.IndexOf('@');
        if (atIndex <= 0 ||
            atIndex == normalized.Length - 1 ||
            atIndex != normalized.LastIndexOf('@') ||
            normalized.Any(char.IsWhiteSpace))
        {
            throw new ArgumentException("Email format is invalid.", nameof(value));
        }

        return new EmailAddress(normalized);
    }

    public override string ToString() => Value;
}
