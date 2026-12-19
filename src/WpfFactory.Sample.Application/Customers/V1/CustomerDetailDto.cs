using WpfFactory.Sample.Domain.Customers.V1;

namespace WpfFactory.Sample.Customers.V1.Application;

public sealed record CustomerDetailDto(
    Guid Id,
    long Version,
    string CustomerCode,
    CustomerType CustomerType,
    bool IsActive,
    string DisplayName,
    string TaxId,
    string? LegalName,
    string? TradeName,
    string? FirstName,
    string? LastName,
    string FiscalAddressLine1,
    string? FiscalAddressLine2,
    string FiscalPostalCode,
    string FiscalCity,
    string FiscalProvince,
    string FiscalCountryCode,
    string? BillingEmail,
    string? BillingPhone,
    string? Notes,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? DeactivatedAtUtc,
    IReadOnlyList<CustomerContactDetailDto> Contacts);

public sealed record CustomerContactDetailDto(
    Guid Id,
    long Version,
    bool IsActive,
    string FullName,
    string? Role,
    string? Email,
    string? Phone,
    string? Mobile,
    bool IsPrimary,
    string? Notes,
    short OrderNo,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? DeactivatedAtUtc);
