namespace WpfFactory.Sample.Customers.V1.Application;

public enum CustomerOperationStatus
{
    Success,
    CustomerNotFound,
    ContactNotFound,
    DuplicateTaxId,
    DuplicateCode,
    InvalidInput,
    ConcurrencyConflict
}

public sealed record CustomerOperationResult(
    CustomerOperationStatus Status,
    CustomerDetailDto? Customer = null,
    string? InvalidField = null)
{
    public static CustomerOperationResult Success(CustomerDetailDto? customer = null) =>
        new(CustomerOperationStatus.Success, customer);

    public static CustomerOperationResult Invalid(string invalidField) =>
        new(CustomerOperationStatus.InvalidInput, InvalidField: invalidField);

    public static CustomerOperationResult CustomerNotFound() =>
        new(CustomerOperationStatus.CustomerNotFound);

    public static CustomerOperationResult ContactNotFound() =>
        new(CustomerOperationStatus.ContactNotFound);

    public static CustomerOperationResult DuplicateTaxId() =>
        new(CustomerOperationStatus.DuplicateTaxId);

    public static CustomerOperationResult DuplicateCode() =>
        new(CustomerOperationStatus.DuplicateCode);

    public static CustomerOperationResult ConcurrencyConflict() =>
        new(CustomerOperationStatus.ConcurrencyConflict);
}
