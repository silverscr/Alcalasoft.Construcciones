using WpfFactory.Sample.Domain.Customers.V1;

namespace WpfFactory.Sample.Customers.V1.Application;

public sealed record CustomerInputDto(
    CustomerType CustomerType,
    string? DisplayName,
    string? TaxId,
    string? LegalName,
    string? TradeName,
    string? FirstName,
    string? LastName,
    string? FiscalAddressLine1,
    string? FiscalAddressLine2,
    string? FiscalPostalCode,
    string? FiscalCity,
    string? FiscalProvince,
    string? FiscalCountryCode,
    string? BillingEmail,
    string? BillingPhone,
    string? Notes);
