using System.Text.RegularExpressions;

namespace WpfFactory.Sample.Domain.Customers.V1;

public sealed record TaxId
{
    private const string NifLetters = "TRWAGMYFPDXBNJZSQVHLCKE";
    private const string CifControlLetters = "JABCDEFGHI";
    private static readonly Regex NifPattern = new(@"^\d{8}[A-Z]$", RegexOptions.Compiled);
    private static readonly Regex NiePattern = new(@"^[XYZ]\d{7}[A-Z]$", RegexOptions.Compiled);
    private static readonly Regex CifPattern = new(@"^[ABCDEFGHJNPQRSUVW]\d{7}[0-9A-J]$", RegexOptions.Compiled);

    private TaxId(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static TaxId Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Tax ID is required.", nameof(value));
        }

        var normalized = Normalize(value);
        if (!IsValid(normalized))
        {
            throw new ArgumentException("Tax ID format is invalid.", nameof(value));
        }

        return new TaxId(normalized);
    }

    public override string ToString() => Value;

    private static string Normalize(string value) =>
        string.Concat(value
            .Trim()
            .ToUpperInvariant()
            .Where(ch => !char.IsWhiteSpace(ch) && ch != '-'));

    private static bool IsValid(string value)
    {
        if (NifPattern.IsMatch(value))
        {
            return IsValidNif(value);
        }

        if (NiePattern.IsMatch(value))
        {
            return IsValidNie(value);
        }

        if (CifPattern.IsMatch(value))
        {
            return IsValidCif(value);
        }

        return false;
    }

    private static bool IsValidNif(string value)
    {
        var digits = int.Parse(value.AsSpan(0, 8));
        var control = NifLetters[digits % 23];
        return value[8] == control;
    }

    private static bool IsValidNie(string value)
    {
        var prefix = value[0] switch
        {
            'X' => '0',
            'Y' => '1',
            'Z' => '2',
            _ => '\0'
        };
        if (prefix == '\0')
        {
            return false;
        }

        var numeric = string.Concat(prefix, value.AsSpan(1, 7).ToString());
        var digits = int.Parse(numeric);
        var control = NifLetters[digits % 23];
        return value[8] == control;
    }

    private static bool IsValidCif(string value)
    {
        var type = value[0];
        var digits = value.AsSpan(1, 7);
        var control = value[8];

        var sumEven = 0;
        var sumOdd = 0;
        for (var index = 0; index < digits.Length; index++)
        {
            var digit = digits[index] - '0';
            if (index % 2 == 0)
            {
                var doubled = digit * 2;
                sumOdd += doubled / 10 + doubled % 10;
            }
            else
            {
                sumEven += digit;
            }
        }

        var controlDigit = (10 - ((sumEven + sumOdd) % 10)) % 10;
        var expectedDigit = (char)('0' + controlDigit);
        var expectedLetter = CifControlLetters[controlDigit];

        if ("PQRSNW".Contains(type))
        {
            return control == expectedLetter;
        }

        if ("ABEH".Contains(type))
        {
            return control == expectedDigit;
        }

        return control == expectedDigit || control == expectedLetter;
    }
}
