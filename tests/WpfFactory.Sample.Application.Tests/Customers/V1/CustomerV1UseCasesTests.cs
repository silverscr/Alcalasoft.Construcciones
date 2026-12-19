using WpfFactory.Sample.Customers.V1.Application;
using WpfFactory.Sample.Domain.Customers.V1;
using Xunit;

namespace WpfFactory.Sample.Application.Tests.Customers.V1;

public sealed class CustomerV1UseCasesTests
{
    [Fact]
    public async Task CreateCustomer_Individual_Succeeds()
    {
        var repository = new FakeCustomerRepository();
        var useCase = new CreateCustomer(repository);

        var result = await useCase.ExecuteAsync(CreateIndividualInput(), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.Success, result.Status);
    }

    [Fact]
    public async Task CreateCustomer_Company_Succeeds()
    {
        var repository = new FakeCustomerRepository();
        var useCase = new CreateCustomer(repository);

        var result = await useCase.ExecuteAsync(CreateCompanyInput(), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.Success, result.Status);
    }

    [Fact]
    public async Task CreateCustomer_DuplicateTaxId_ReturnsDuplicate()
    {
        var repository = new FakeCustomerRepository
        {
            TaxIdExistsHandler = (_, _, _) => Task.FromResult(true)
        };
        var useCase = new CreateCustomer(repository);

        var result = await useCase.ExecuteAsync(CreateCompanyInput(), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.DuplicateTaxId, result.Status);
    }

    [Fact]
    public async Task UpdateCustomer_Success_ReturnsSuccess()
    {
        var repository = new FakeCustomerRepository();
        var useCase = new UpdateCustomer(repository);

        var result = await useCase.ExecuteAsync(Guid.NewGuid(), 3, CreateCompanyInput(), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.Success, result.Status);
    }

    [Fact]
    public async Task UpdateCustomer_ConcurrencyConflict_ReturnsConflict()
    {
        var repository = new FakeCustomerRepository
        {
            UpdateHandler = (_, _, _, _) => Task.FromResult(CustomerUpdateResult.ConcurrencyConflict)
        };
        var useCase = new UpdateCustomer(repository);

        var result = await useCase.ExecuteAsync(Guid.NewGuid(), 3, CreateCompanyInput(), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.ConcurrencyConflict, result.Status);
    }

    [Fact]
    public async Task GetCustomerById_WhenFound_ReturnsCustomer()
    {
        var customer = FakeCustomerRepository.BuildCustomer();
        var repository = new FakeCustomerRepository
        {
            GetByIdHandler = (_, _) => Task.FromResult<CustomerDetailDto?>(customer)
        };
        var useCase = new GetCustomerById(repository);

        var result = await useCase.ExecuteAsync(customer.Id, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.Success, result.Status);
        Assert.Equal(customer.Id, result.Customer?.Id);
    }

    [Fact]
    public async Task GetCustomerById_WhenMissing_ReturnsNotFound()
    {
        var useCase = new GetCustomerById(new FakeCustomerRepository());

        var result = await useCase.ExecuteAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.CustomerNotFound, result.Status);
    }

    [Fact]
    public async Task AddCustomerContact_Success_ReturnsSuccess()
    {
        var useCase = new AddCustomerContact(new FakeCustomerRepository());

        var result = await useCase.ExecuteAsync(
            Guid.NewGuid(),
            3,
            new CustomerContactInputDto("María López", "Administración", "maria@example.com", null, null, false, null, 0),
            TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.Success, result.Status);
    }

    [Fact]
    public async Task DeactivateCustomerContact_Success_ReturnsSuccess()
    {
        var useCase = new DeactivateCustomerContact(new FakeCustomerRepository());

        var result = await useCase.ExecuteAsync(Guid.NewGuid(), Guid.NewGuid(), 3, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.Success, result.Status);
    }

    [Fact]
    public async Task SearchCustomers_ForwardsCriteriaAndPagination()
    {
        var expected = new PagedResultDto<CustomerListItemDto>(
            [new CustomerListItemDto(Guid.NewGuid(), 2, "CLI-00000001", "Cliente Demo", CustomerType.Company, "B25135379", true, null, null, null)],
            1,
            2,
            10);
        var repository = new FakeCustomerRepository
        {
            SearchHandler = (_, _) => Task.FromResult(expected)
        };
        var useCase = new SearchCustomers(repository);

        var result = await useCase.ExecuteAsync(
            new CustomerSearchCriteriaDto(" demo ", CustomerType.Company, true, Page: 2, PageSize: 10),
            TestContext.Current.CancellationToken);

        Assert.Equal(expected, result);
        Assert.Equal("demo", repository.LastSearchCriteria?.Term);
        Assert.Equal(CustomerType.Company, repository.LastSearchCriteria?.CustomerType);
        Assert.True(repository.LastSearchCriteria?.IsActive);
        Assert.Equal(2, repository.LastSearchCriteria?.Page);
        Assert.Equal(10, repository.LastSearchCriteria?.PageSize);
    }

    [Fact]
    public async Task DeactivateCustomer_Success_ReturnsSuccess()
    {
        var useCase = new DeactivateCustomer(new FakeCustomerRepository());

        var result = await useCase.ExecuteAsync(Guid.NewGuid(), 5, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.Success, result.Status);
    }

    [Fact]
    public async Task DeactivateCustomer_Conflict_ReturnsConflict()
    {
        var repository = new FakeCustomerRepository
        {
            DeactivateHandler = (_, _, _) => Task.FromResult(CustomerMutationResult.ConcurrencyConflict)
        };
        var useCase = new DeactivateCustomer(repository);

        var result = await useCase.ExecuteAsync(Guid.NewGuid(), 5, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.ConcurrencyConflict, result.Status);
    }

    [Fact]
    public async Task ReactivateCustomer_Success_ReturnsSuccess()
    {
        var useCase = new ReactivateCustomer(new FakeCustomerRepository());

        var result = await useCase.ExecuteAsync(Guid.NewGuid(), 5, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.Success, result.Status);
    }

    [Fact]
    public async Task ReactivateCustomer_Conflict_ReturnsConflict()
    {
        var repository = new FakeCustomerRepository
        {
            ReactivateHandler = (_, _, _) => Task.FromResult(CustomerMutationResult.ConcurrencyConflict)
        };
        var useCase = new ReactivateCustomer(repository);

        var result = await useCase.ExecuteAsync(Guid.NewGuid(), 5, TestContext.Current.CancellationToken);

        Assert.Equal(CustomerOperationStatus.ConcurrencyConflict, result.Status);
    }

    [Fact]
    public async Task UseCases_WhenCancelled_PropagateCancellation()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var create = new CreateCustomer(new FakeCustomerRepository());
        var search = new SearchCustomers(new FakeCustomerRepository());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => create.ExecuteAsync(CreateCompanyInput(), source.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            search.ExecuteAsync(new CustomerSearchCriteriaDto(null, null, null), source.Token));
    }

    private static CustomerInputDto CreateCompanyInput() =>
        new(
            CustomerType.Company,
            "Constructora Demo",
            "12345678Z",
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
            "admin@demo.es",
            "+34 911 000 111",
            null);

    private static CustomerInputDto CreateIndividualInput() =>
        new(
            CustomerType.Individual,
            "Ana García",
            "12345678Z",
            null,
            null,
            "Ana",
            "García",
            "Calle Mayor 10",
            null,
            "28001",
            "Madrid",
            "Madrid",
            "ES",
            null,
            null,
            null);
}
