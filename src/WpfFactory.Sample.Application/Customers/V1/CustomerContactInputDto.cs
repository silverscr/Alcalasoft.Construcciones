namespace WpfFactory.Sample.Customers.V1.Application;

public sealed record CustomerContactInputDto(
    string? FullName,
    string? Role,
    string? Email,
    string? Phone,
    string? Mobile,
    bool IsPrimary,
    string? Notes,
    short OrderNo);
