using WpfFactory.Sample.Customers.V1.Application;
using WpfFactory.Sample.Domain.Customers.V1;

namespace WpfFactory.Sample.Application.Tests.Customers.V1;

internal sealed class FakeCustomerRepository : ICustomerRepository
{
    public Func<string, Guid?, CancellationToken, Task<bool>> TaxIdExistsHandler { get; set; } =
        (_, _, _) => Task.FromResult(false);

    public Func<CustomerInputDto, CancellationToken, Task<CustomerCreateResult>> CreateHandler { get; set; } =
        (_, _) => Task.FromResult(CustomerCreateResult.Success);

    public Func<Guid, long, CustomerInputDto, CancellationToken, Task<CustomerUpdateResult>> UpdateHandler { get; set; } =
        (_, _, _, _) => Task.FromResult(CustomerUpdateResult.Success);

    public Func<Guid, CancellationToken, Task<CustomerDetailDto?>> GetByIdHandler { get; set; } =
        (_, _) => Task.FromResult<CustomerDetailDto?>(null);

    public Func<CustomerSearchCriteriaDto, CancellationToken, Task<PagedResultDto<CustomerListItemDto>>> SearchHandler { get; set; } =
        (_, _) => Task.FromResult(new PagedResultDto<CustomerListItemDto>([], 0, 1, 25));

    public Func<Guid, long, CancellationToken, Task<CustomerMutationResult>> DeactivateHandler { get; set; } =
        (_, _, _) => Task.FromResult(CustomerMutationResult.Success);

    public Func<Guid, long, CancellationToken, Task<CustomerMutationResult>> ReactivateHandler { get; set; } =
        (_, _, _) => Task.FromResult(CustomerMutationResult.Success);

    public Func<Guid, long, CustomerContactInputDto, CancellationToken, Task<CustomerMutationResult>> AddContactHandler { get; set; } =
        (_, _, _, _) => Task.FromResult(CustomerMutationResult.Success);

    public Func<Guid, Guid, long, CustomerContactInputDto, CancellationToken, Task<CustomerMutationResult>> UpdateContactHandler { get; set; } =
        (_, _, _, _, _) => Task.FromResult(CustomerMutationResult.Success);

    public Func<Guid, Guid, long, CancellationToken, Task<CustomerMutationResult>> DeactivateContactHandler { get; set; } =
        (_, _, _, _) => Task.FromResult(CustomerMutationResult.Success);

    public Func<Guid, Guid, long, CancellationToken, Task<CustomerMutationResult>> SetPrimaryContactHandler { get; set; } =
        (_, _, _, _) => Task.FromResult(CustomerMutationResult.Success);

    public List<string> TaxIdExistsChecks { get; } = [];
    public CustomerSearchCriteriaDto? LastSearchCriteria { get; private set; }

    public Task<bool> TaxIdExistsAsync(string normalizedTaxId, Guid? excludedCustomerId = null, CancellationToken cancellationToken = default)
    {
        TaxIdExistsChecks.Add(normalizedTaxId);
        return TaxIdExistsHandler(normalizedTaxId, excludedCustomerId, cancellationToken);
    }

    public Task<CustomerCreateResult> CreateAsync(CustomerInputDto input, CancellationToken cancellationToken = default) =>
        CreateHandler(input, cancellationToken);

    public Task<CustomerUpdateResult> UpdateAsync(Guid customerId, long expectedVersion, CustomerInputDto input, CancellationToken cancellationToken = default) =>
        UpdateHandler(customerId, expectedVersion, input, cancellationToken);

    public Task<CustomerDetailDto?> GetByIdAsync(Guid customerId, CancellationToken cancellationToken = default) =>
        GetByIdHandler(customerId, cancellationToken);

    public Task<PagedResultDto<CustomerListItemDto>> SearchAsync(CustomerSearchCriteriaDto criteria, CancellationToken cancellationToken = default)
    {
        LastSearchCriteria = criteria;
        return SearchHandler(criteria, cancellationToken);
    }

    public Task<CustomerMutationResult> DeactivateAsync(Guid customerId, long expectedVersion, CancellationToken cancellationToken = default) =>
        DeactivateHandler(customerId, expectedVersion, cancellationToken);

    public Task<CustomerMutationResult> ReactivateAsync(Guid customerId, long expectedVersion, CancellationToken cancellationToken = default) =>
        ReactivateHandler(customerId, expectedVersion, cancellationToken);

    public Task<CustomerMutationResult> AddContactAsync(Guid customerId, long expectedVersion, CustomerContactInputDto input, CancellationToken cancellationToken = default) =>
        AddContactHandler(customerId, expectedVersion, input, cancellationToken);

    public Task<CustomerMutationResult> UpdateContactAsync(Guid customerId, Guid contactId, long expectedVersion, CustomerContactInputDto input, CancellationToken cancellationToken = default) =>
        UpdateContactHandler(customerId, contactId, expectedVersion, input, cancellationToken);

    public Task<CustomerMutationResult> DeactivateContactAsync(Guid customerId, Guid contactId, long expectedVersion, CancellationToken cancellationToken = default) =>
        DeactivateContactHandler(customerId, contactId, expectedVersion, cancellationToken);

    public Task<CustomerMutationResult> SetPrimaryContactAsync(Guid customerId, Guid contactId, long expectedVersion, CancellationToken cancellationToken = default) =>
        SetPrimaryContactHandler(customerId, contactId, expectedVersion, cancellationToken);

    public static CustomerDetailDto BuildCustomer(Guid? id = null, long version = 1, bool isActive = true) =>
        new(
            id ?? Guid.NewGuid(),
            version,
            "CLI-00000001",
            CustomerType.Company,
            isActive,
            "Cliente Demo",
            "B25135379",
            "Constructora Demo S.L.",
            null,
            null,
            null,
            "Calle Mayor 10",
            null,
            "28001",
            "Madrid",
            "Madrid",
            "ES",
            null,
            null,
            null,
            DateTime.UtcNow,
            DateTime.UtcNow,
            isActive ? null : DateTime.UtcNow,
            []);
}
