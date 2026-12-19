using System.Data;
using System.Data.Common;
using WpfFactory.Sample.Customers.V1.Application;
using WpfFactory.Sample.Domain.Customers.V1;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;
using WpfFactory.Sample.Infrastructure.Firebird.Customers.V1;
using WpfFactory.Sample.Infrastructure.Firebird.Migrations;
using WpfFactory.Sample.Infrastructure.Tests.Customers;
using WpfFactory.Sample.Infrastructure.Tests.Firebird.Integration;
using Xunit;

namespace WpfFactory.Sample.Infrastructure.Tests.Customers.V1;

[Collection(FirebirdCustomerRepositoryIntegrationCollection.CollectionName)]
public sealed class FirebirdCustomerRepositoryV1IntegrationTests
{
    [Fact]
    public async Task CreateAndGetById_PersistsCustomerWithGeneratedCode()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);

        var create = await context.Repository.CreateAsync(
            CreateCompanyInput(scope, "TAX-A"),
            TestContext.Current.CancellationToken);
        Assert.Equal(CustomerCreateResult.Success, create);

        var page = await context.Repository.SearchAsync(
            new CustomerSearchCriteriaDto(scope, null, true, 1, 10),
            TestContext.Current.CancellationToken);
        var item = Assert.Single(page.Items);
        Assert.StartsWith("CLI-", item.CustomerCode, StringComparison.Ordinal);

        var detail = await context.Repository.GetByIdAsync(item.Id, TestContext.Current.CancellationToken);
        var customer = Assert.IsType<CustomerDetailDto>(detail);
        Assert.Equal(scope, customer.DisplayName);
        Assert.Equal("TAX-A", customer.TaxId);
        Assert.Equal(1, customer.Version);
        Assert.True(customer.IsActive);
    }

    [Fact]
    public async Task AddContact_FirstContactBecomesPrimary()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);
        await context.Repository.CreateAsync(
            CreateCompanyInput(scope, "TAX-B"),
            TestContext.Current.CancellationToken);
        var customer = await GetSingleScopedCustomerAsync(context, scope);

        var add = await context.Repository.AddContactAsync(
            customer.Id,
            customer.Version,
            new CustomerContactInputDto("María López", "Administración", "maria@example.com", null, null, false, null, 0),
            TestContext.Current.CancellationToken);
        Assert.Equal(CustomerMutationResult.Success, add);

        var detail = await context.Repository.GetByIdAsync(customer.Id, TestContext.Current.CancellationToken);
        var persisted = Assert.IsType<CustomerDetailDto>(detail);
        var contact = Assert.Single(persisted.Contacts);
        Assert.True(contact.IsPrimary);
        Assert.True(contact.IsActive);
    }

    [Fact]
    public async Task SetPrimaryContact_ChangesSinglePrimary()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);
        await context.Repository.CreateAsync(
            CreateCompanyInput(scope, "TAX-C"),
            TestContext.Current.CancellationToken);
        var customer = await GetSingleScopedCustomerAsync(context, scope);

        Assert.Equal(CustomerMutationResult.Success, await context.Repository.AddContactAsync(
            customer.Id,
            customer.Version,
            new CustomerContactInputDto("María López", "Administración", "maria@example.com", null, null, true, null, 0),
            TestContext.Current.CancellationToken));

        var detailAfterFirst = await context.Repository.GetByIdAsync(customer.Id, TestContext.Current.CancellationToken);
        var current = Assert.IsType<CustomerDetailDto>(detailAfterFirst);

        Assert.Equal(CustomerMutationResult.Success, await context.Repository.AddContactAsync(
            customer.Id,
            current.Version,
            new CustomerContactInputDto("Pablo Díaz", "Compras", null, "+34 911 000 111", null, false, null, 1),
            TestContext.Current.CancellationToken));

        var detailAfterSecond = await context.Repository.GetByIdAsync(customer.Id, TestContext.Current.CancellationToken);
        var secondState = Assert.IsType<CustomerDetailDto>(detailAfterSecond);
        var secondContact = secondState.Contacts.Single(contact => contact.FullName == "Pablo Díaz");

        Assert.Equal(CustomerMutationResult.Success, await context.Repository.SetPrimaryContactAsync(
            customer.Id,
            secondContact.Id,
            secondState.Version,
            TestContext.Current.CancellationToken));

        var finalDetail = await context.Repository.GetByIdAsync(customer.Id, TestContext.Current.CancellationToken);
        var finalState = Assert.IsType<CustomerDetailDto>(finalDetail);
        Assert.Single(finalState.Contacts, contact => contact.IsPrimary);
        Assert.True(finalState.Contacts.Single(contact => contact.Id == secondContact.Id).IsPrimary);
    }

    [Fact]
    public async Task SearchAndPaging_AreServerSide()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);
        await context.Repository.CreateAsync(CreateCompanyInput($"{scope}-01", "TAX-D1"), TestContext.Current.CancellationToken);
        await context.Repository.CreateAsync(CreateCompanyInput($"{scope}-02", "TAX-D2"), TestContext.Current.CancellationToken);
        await context.Repository.CreateAsync(CreateCompanyInput($"{scope}-03", "TAX-D3"), TestContext.Current.CancellationToken);

        var page1 = await context.Repository.SearchAsync(
            new CustomerSearchCriteriaDto(scope, CustomerType.Company, true, 1, 2),
            TestContext.Current.CancellationToken);
        var page2 = await context.Repository.SearchAsync(
            new CustomerSearchCriteriaDto(scope, CustomerType.Company, true, 2, 2),
            TestContext.Current.CancellationToken);

        Assert.Equal(3, page1.TotalCount);
        Assert.Equal(2, page1.Items.Count);
        Assert.Single(page2.Items);
    }

    [Fact]
    public async Task DeactivateAndReactivate_UseOptimisticConcurrency()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);
        await context.Repository.CreateAsync(CreateCompanyInput(scope, "TAX-E"), TestContext.Current.CancellationToken);
        var customer = await GetSingleScopedCustomerAsync(context, scope);

        var deactivate = await context.Repository.DeactivateAsync(
            customer.Id,
            customer.Version,
            TestContext.Current.CancellationToken);
        Assert.Equal(CustomerMutationResult.Success, deactivate);

        var staleDeactivate = await context.Repository.DeactivateAsync(
            customer.Id,
            customer.Version,
            TestContext.Current.CancellationToken);
        Assert.Equal(CustomerMutationResult.ConcurrencyConflict, staleDeactivate);

        var afterDeactivate = await context.Repository.GetByIdAsync(customer.Id, TestContext.Current.CancellationToken);
        var deactivatedState = Assert.IsType<CustomerDetailDto>(afterDeactivate);
        Assert.False(deactivatedState.IsActive);

        var reactivate = await context.Repository.ReactivateAsync(
            customer.Id,
            deactivatedState.Version,
            TestContext.Current.CancellationToken);
        Assert.Equal(CustomerMutationResult.Success, reactivate);

        var finalState = await context.Repository.GetByIdAsync(customer.Id, TestContext.Current.CancellationToken);
        Assert.True(Assert.IsType<CustomerDetailDto>(finalState).IsActive);
    }

    [Fact]
    public async Task TaxIdExistsAsync_RespectsExcludedCustomerId()
    {
        var context = await TryConfigureAsync();
        if (context is null)
        {
            return;
        }

        var scope = NewScope();
        await DeleteScopedRowsAsync(context, scope);
        await context.Repository.CreateAsync(CreateCompanyInput(scope, "TAX-F"), TestContext.Current.CancellationToken);
        var customer = await GetSingleScopedCustomerAsync(context, scope);

        var exists = await context.Repository.TaxIdExistsAsync("TAX-F", null, TestContext.Current.CancellationToken);
        var excluded = await context.Repository.TaxIdExistsAsync("TAX-F", customer.Id, TestContext.Current.CancellationToken);

        Assert.True(exists);
        Assert.False(excluded);
    }

    private static async Task<TestContextData?> TryConfigureAsync()
    {
        var settings = FirebirdIntegrationSettings.FromEnvironment();
        if (!settings.IsConfigured)
        {
            return null;
        }

        await FirebirdIntegrationDatabaseBootstrapper
            .EnsureReadyAsync(settings, TestContext.Current.CancellationToken);

        var appOptions = FirebirdIntegrationTestOptionsFactory.CreateApplicationOptions(settings);
        var context = new TestContextData(
            new FirebirdCustomerRepository(appOptions),
            appOptions,
            settings,
            new FirebirdDbConnectionFactory());

        if (!await EnsureSchemaReadyAsync(context))
        {
            return null;
        }

        return context;
    }

    private static async Task<bool> EnsureSchemaReadyAsync(TestContextData context)
    {
        if (await CustomerV1TableExistsAsync(context))
        {
            return true;
        }

        if (!context.Settings.HasBootstrapCredentials)
        {
            return false;
        }

        var bootstrapOptions = FirebirdIntegrationTestOptionsFactory.CreateBootstrapOptions(context.Settings);
        var migrationRunner = new FirebirdMigrationRunner(bootstrapOptions);
        _ = await migrationRunner.RunAsync(TestContext.Current.CancellationToken);

        if (!string.Equals(context.Settings.User, context.Settings.BootstrapUser, StringComparison.OrdinalIgnoreCase))
        {
            await GrantCustomerV1PermissionsAsync(context, bootstrapOptions);
        }

        return await CustomerV1TableExistsAsync(context);
    }

    private static async Task GrantCustomerV1PermissionsAsync(TestContextData context, FirebirdConnectionOptions bootstrapOptions)
    {
        var user = ValidateIdentifier(context.Settings.User);
        await using var connection = context.ConnectionFactory.Create(bootstrapOptions);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        await ExecuteNonQueryAsync(connection, $"GRANT SELECT, INSERT, UPDATE, DELETE ON CUSTOMER_V1 TO {user}");
        await ExecuteNonQueryAsync(connection, $"GRANT SELECT, INSERT, UPDATE, DELETE ON CUSTOMER_CONTACT_V1 TO {user}");
        try
        {
            await ExecuteNonQueryAsync(connection, $"GRANT USAGE ON SEQUENCE GEN_CUSTOMER_V1_CODE TO {user}");
        }
        catch
        {
            // Some Firebird versions or configurations may not require/allow explicit sequence grants.
        }
    }

    private static async Task ExecuteNonQueryAsync(DbConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        _ = await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<bool> CustomerV1TableExistsAsync(TestContextData context)
    {
        await using var connection = context.ConnectionFactory.Create(context.Options);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 1
            FROM RDB$RELATIONS
            WHERE RDB$RELATION_NAME = 'CUSTOMER_V1'
              AND COALESCE(RDB$SYSTEM_FLAG, 0) = 0
            """;

        var scalar = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
        return scalar is not null and not DBNull;
    }

    private static async Task DeleteScopedRowsAsync(TestContextData context, string scope)
    {
        await using var connection = context.ConnectionFactory.Create(context.Options);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            DELETE FROM CUSTOMER_V1
            WHERE DISPLAY_NAME STARTING WITH @PREFIX
            """;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@PREFIX";
        parameter.DbType = DbType.String;
        parameter.Value = scope;
        command.Parameters.Add(parameter);
        _ = await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<CustomerListItemDto> GetSingleScopedCustomerAsync(TestContextData context, string scope)
    {
        var page = await context.Repository.SearchAsync(
            new CustomerSearchCriteriaDto(scope, null, null, 1, 10),
            TestContext.Current.CancellationToken);
        return Assert.Single(page.Items);
    }

    private static CustomerInputDto CreateCompanyInput(string displayName, string taxId) =>
        new(
            CustomerType.Company,
            displayName,
            taxId,
            $"{displayName} S.L.",
            null,
            null,
            null,
            "Calle Mayor 10",
            null,
            "28001",
            "Madrid",
            "Madrid",
            "ES",
            "admin@example.com",
            "+34 911 000 111",
            null);

    private static string NewScope() => $"IT-CUSTV1-{Guid.NewGuid():N}"[..20];

    private static string ValidateIdentifier(string? identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            throw new InvalidOperationException("The identifier is required.");
        }

        var trimmed = identifier.Trim();
        if (trimmed.Any(ch => !char.IsLetterOrDigit(ch) && ch != '_' && ch != '$'))
        {
            throw new InvalidOperationException("The identifier contains unsupported characters.");
        }

        return trimmed;
    }

    private sealed record TestContextData(
        FirebirdCustomerRepository Repository,
        FirebirdConnectionOptions Options,
        FirebirdIntegrationSettings Settings,
        FirebirdDbConnectionFactory ConnectionFactory);
}
