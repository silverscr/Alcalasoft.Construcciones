using WpfFactory.Sample.Domain.Customers.V1;

namespace WpfFactory.Sample.Customers.V1.Application;

public sealed record CustomerListItemDto(
    Guid Id,
    long Version,
    string CustomerCode,
    string DisplayName,
    CustomerType CustomerType,
    string TaxId,
    bool IsActive,
    string? PrimaryContactName,
    string? PrimaryContactPhone,
    string? PrimaryContactEmail);
