namespace WpfFactory.Sample.Domain.Customers.V1;

public sealed class CustomerContact
{
    private CustomerContact(
        Guid id,
        Guid customerId,
        long version,
        string fullName,
        string? role,
        EmailAddress? email,
        PhoneNumber? phone,
        PhoneNumber? mobile,
        bool isPrimary,
        string? notes,
        short orderNo,
        bool isActive,
        DateTime createdAtUtc,
        DateTime updatedAtUtc,
        DateTime? deactivatedAtUtc)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Contact ID cannot be empty.", nameof(id));
        }

        if (customerId == Guid.Empty)
        {
            throw new ArgumentException("Customer ID cannot be empty.", nameof(customerId));
        }

        if (version < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(version), "Contact version must be at least 1.");
        }

        if (orderNo < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(orderNo), "Order number cannot be negative.");
        }

        if (createdAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Created timestamp must be UTC.", nameof(createdAtUtc));
        }

        if (updatedAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Updated timestamp must be UTC.", nameof(updatedAtUtc));
        }

        if (deactivatedAtUtc is not null && deactivatedAtUtc.Value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Deactivation timestamp must be UTC.", nameof(deactivatedAtUtc));
        }

        Id = id;
        CustomerId = customerId;
        Version = version;
        FullName = NormalizeRequired(fullName, nameof(fullName), 150);
        Role = NormalizeOptional(role, 100);
        Email = email;
        Phone = phone;
        Mobile = mobile;
        IsPrimary = isPrimary;
        Notes = NormalizeOptional(notes, 500);
        OrderNo = orderNo;
        IsActive = isActive;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
        DeactivatedAtUtc = deactivatedAtUtc;

        EnsureAtLeastOneContactChannel();
    }

    public Guid Id { get; }
    public Guid CustomerId { get; }
    public long Version { get; }
    public bool IsActive { get; private set; }
    public string FullName { get; }
    public string? Role { get; }
    public EmailAddress? Email { get; }
    public PhoneNumber? Phone { get; }
    public PhoneNumber? Mobile { get; }
    public bool IsPrimary { get; private set; }
    public string? Notes { get; }
    public short OrderNo { get; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }
    public DateTime? DeactivatedAtUtc { get; private set; }

    public static CustomerContact Create(
        Guid customerId,
        string? fullName,
        string? role,
        EmailAddress? email,
        PhoneNumber? phone,
        PhoneNumber? mobile,
        bool isPrimary,
        string? notes,
        short orderNo,
        DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be UTC.", nameof(utcNow));
        }

        return new CustomerContact(
            Guid.NewGuid(),
            customerId,
            1,
            fullName ?? string.Empty,
            role,
            email,
            phone,
            mobile,
            isPrimary,
            notes,
            orderNo,
            true,
            utcNow,
            utcNow,
            null);
    }

    public void SetPrimary(bool isPrimary, DateTime utcNow)
    {
        if (!IsActive && isPrimary)
        {
            throw new InvalidOperationException("Inactive contacts cannot be primary.");
        }

        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be UTC.", nameof(utcNow));
        }

        IsPrimary = isPrimary;
        UpdatedAtUtc = utcNow;
    }

    public void Deactivate(DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be UTC.", nameof(utcNow));
        }

        if (!IsActive)
        {
            return;
        }

        IsActive = false;
        IsPrimary = false;
        DeactivatedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    private void EnsureAtLeastOneContactChannel()
    {
        if (Email is null && Phone is null && Mobile is null)
        {
            throw new ArgumentException(
                "At least one contact channel is required.",
                nameof(Email));
        }
    }

    private static string NormalizeRequired(string? value, string paramName, int maxLength)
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

    private static string? NormalizeOptional(string? value, int maxLength)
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
