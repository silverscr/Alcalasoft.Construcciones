namespace WpfFactory.Sample.Customers.V1.Application;

public interface ICustomerRepository
{
    Task<bool> TaxIdExistsAsync(
        string normalizedTaxId,
        Guid? excludedCustomerId = null,
        CancellationToken cancellationToken = default);

    Task<CustomerCreateResult> CreateAsync(
        CustomerInputDto input,
        CancellationToken cancellationToken = default);

    Task<CustomerUpdateResult> UpdateAsync(
        Guid customerId,
        long expectedVersion,
        CustomerInputDto input,
        CancellationToken cancellationToken = default);

    Task<CustomerDetailDto?> GetByIdAsync(
        Guid customerId,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<CustomerListItemDto>> SearchAsync(
        CustomerSearchCriteriaDto criteria,
        CancellationToken cancellationToken = default);

    Task<CustomerMutationResult> DeactivateAsync(
        Guid customerId,
        long expectedVersion,
        CancellationToken cancellationToken = default);

    Task<CustomerMutationResult> ReactivateAsync(
        Guid customerId,
        long expectedVersion,
        CancellationToken cancellationToken = default);

    Task<CustomerMutationResult> AddContactAsync(
        Guid customerId,
        long expectedVersion,
        CustomerContactInputDto input,
        CancellationToken cancellationToken = default);

    Task<CustomerMutationResult> UpdateContactAsync(
        Guid customerId,
        Guid contactId,
        long expectedVersion,
        CustomerContactInputDto input,
        CancellationToken cancellationToken = default);

    Task<CustomerMutationResult> DeactivateContactAsync(
        Guid customerId,
        Guid contactId,
        long expectedVersion,
        CancellationToken cancellationToken = default);

    Task<CustomerMutationResult> SetPrimaryContactAsync(
        Guid customerId,
        Guid contactId,
        long expectedVersion,
        CancellationToken cancellationToken = default);
}

public enum CustomerCreateResult
{
    Success,
    DuplicateTaxId,
    DuplicateCode
}

public enum CustomerUpdateResult
{
    Success,
    CustomerNotFound,
    DuplicateTaxId,
    ConcurrencyConflict
}

public enum CustomerMutationResult
{
    Success,
    CustomerNotFound,
    ContactNotFound,
    ConcurrencyConflict
}
