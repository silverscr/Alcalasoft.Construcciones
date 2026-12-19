using WpfFactory.Sample.Domain.Customers.V1;

namespace WpfFactory.Sample.Customers.V1.Application;

public sealed record CustomerSearchCriteriaDto(
    string? Term,
    CustomerType? CustomerType,
    bool? IsActive,
    int Page = 1,
    int PageSize = 25);
