namespace WpfFactory.Sample.Domain.Customers.V1;

public sealed class Customer
{
    private readonly List<CustomerContact> _contacts;

    private Customer(
        Guid id,
        long version,
        CustomerCode customerCode,
        CustomerType customerType,
        bool isActive,
        string displayName,
        TaxId taxId,
        string? legalName,
        string? tradeName,
        string? firstName,
        string? lastName,
        PostalAddress fiscalAddress,
        EmailAddress? billingEmail,
        PhoneNumber? billingPhone,
        string? notes,
        DateTime createdAtUtc,
        DateTime updatedAtUtc,
        DateTime? deactivatedAtUtc,
        IEnumerable<CustomerContact>? contacts)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Customer ID cannot be empty.", nameof(id));
        }

        if (version < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(version), "Customer version must be at least 1.");
        }

        ArgumentNullException.ThrowIfNull(customerCode);
        ArgumentNullException.ThrowIfNull(taxId);
        ArgumentNullException.ThrowIfNull(fiscalAddress);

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
        Version = version;
        CustomerCode = customerCode;
        CustomerType = customerType;
        IsActive = isActive;
        DisplayName = NormalizeRequired(displayName, nameof(displayName), minLength: 3, maxLength: 200);
        TaxId = taxId;
        LegalName = NormalizeOptional(legalName, 200);
        TradeName = NormalizeOptional(tradeName, 200);
        FirstName = NormalizeOptional(firstName, 120);
        LastName = NormalizeOptional(lastName, 120);
        FiscalAddress = fiscalAddress;
        BillingEmail = billingEmail;
        BillingPhone = billingPhone;
        Notes = NormalizeOptional(notes, 4000);
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
        DeactivatedAtUtc = deactivatedAtUtc;
        _contacts = contacts?.ToList() ?? [];

        ValidateCustomerTypeData();
        ValidateContactsOwnership();
        EnsureSingleActivePrimaryContact();
    }

    public Guid Id { get; }
    public long Version { get; }
    public CustomerCode CustomerCode { get; }
    public CustomerType CustomerType { get; }
    public bool IsActive { get; private set; }
    public string DisplayName { get; }
    public TaxId TaxId { get; }
    public string? LegalName { get; }
    public string? TradeName { get; }
    public string? FirstName { get; }
    public string? LastName { get; }
    public PostalAddress FiscalAddress { get; }
    public EmailAddress? BillingEmail { get; }
    public PhoneNumber? BillingPhone { get; }
    public string? Notes { get; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }
    public DateTime? DeactivatedAtUtc { get; private set; }
    public IReadOnlyList<CustomerContact> Contacts => _contacts;

    public static Customer Create(
        CustomerCode customerCode,
        CustomerType customerType,
        string? displayName,
        TaxId taxId,
        string? legalName,
        string? tradeName,
        string? firstName,
        string? lastName,
        PostalAddress fiscalAddress,
        EmailAddress? billingEmail,
        PhoneNumber? billingPhone,
        string? notes,
        DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be UTC.", nameof(utcNow));
        }

        return new Customer(
            Guid.NewGuid(),
            1,
            customerCode,
            customerType,
            true,
            displayName ?? string.Empty,
            taxId,
            legalName,
            tradeName,
            firstName,
            lastName,
            fiscalAddress,
            billingEmail,
            billingPhone,
            notes,
            utcNow,
            utcNow,
            null,
            null);
    }

    public void AddContact(CustomerContact contact, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(contact);
        EnsureUtc(utcNow, nameof(utcNow));
        if (contact.CustomerId != Id)
        {
            throw new ArgumentException("Contact does not belong to this customer.", nameof(contact));
        }

        var noPrimaryContact = _contacts.All(item => !item.IsActive || !item.IsPrimary);
        if (contact.IsPrimary)
        {
            ClearPrimaryContact(utcNow);
        }
        else if (contact.IsActive && noPrimaryContact)
        {
            contact.SetPrimary(true, utcNow);
        }

        _contacts.Add(contact);
        UpdatedAtUtc = utcNow;
        EnsureSingleActivePrimaryContact();
    }

    public void SetPrimaryContact(Guid contactId, DateTime utcNow)
    {
        EnsureUtc(utcNow, nameof(utcNow));
        if (contactId == Guid.Empty)
        {
            throw new ArgumentException("Contact ID cannot be empty.", nameof(contactId));
        }

        var target = _contacts.SingleOrDefault(item => item.Id == contactId)
            ?? throw new InvalidOperationException("Contact was not found.");
        if (!target.IsActive)
        {
            throw new InvalidOperationException("Inactive contacts cannot be primary.");
        }

        ClearPrimaryContact(utcNow);
        target.SetPrimary(true, utcNow);
        UpdatedAtUtc = utcNow;
        EnsureSingleActivePrimaryContact();
    }

    private void ValidateCustomerTypeData()
    {
        if (CustomerType == CustomerType.Company)
        {
            if (string.IsNullOrWhiteSpace(LegalName))
            {
                throw new ArgumentException("Legal name is required for company customers.", nameof(LegalName));
            }

            return;
        }

        if (CustomerType == CustomerType.Individual)
        {
            if (string.IsNullOrWhiteSpace(FirstName))
            {
                throw new ArgumentException("First name is required for individual customers.", nameof(FirstName));
            }

            if (string.IsNullOrWhiteSpace(LastName))
            {
                throw new ArgumentException("Last name is required for individual customers.", nameof(LastName));
            }

            return;
        }

        throw new ArgumentOutOfRangeException(nameof(CustomerType), "Unsupported customer type.");
    }

    private void ValidateContactsOwnership()
    {
        if (_contacts.Any(contact => contact.CustomerId != Id))
        {
            throw new ArgumentException("Every contact must belong to the customer.", nameof(_contacts));
        }
    }

    private void EnsureSingleActivePrimaryContact()
    {
        var activePrimaryCount = _contacts.Count(contact => contact.IsActive && contact.IsPrimary);
        if (activePrimaryCount > 1)
        {
            throw new InvalidOperationException("Only one active primary contact is allowed.");
        }
    }

    private void ClearPrimaryContact(DateTime utcNow)
    {
        foreach (var contact in _contacts.Where(item => item.IsPrimary))
        {
            contact.SetPrimary(false, utcNow);
        }
    }

    private static void EnsureUtc(DateTime value, string paramName)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be UTC.", paramName);
        }
    }

    private static string NormalizeRequired(string? value, string paramName, int minLength, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", paramName);
        }

        var normalized = value.Trim();
        if (normalized.Length < minLength)
        {
            throw new ArgumentException("Value is too short.", paramName);
        }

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
