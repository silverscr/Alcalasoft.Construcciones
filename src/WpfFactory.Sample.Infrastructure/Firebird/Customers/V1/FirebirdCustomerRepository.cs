using System.Data;
using System.Data.Common;
using FirebirdSql.Data.FirebirdClient;
using WpfFactory.Sample.Customers.V1.Application;
using WpfFactory.Sample.Domain.Customers.V1;
using WpfFactory.Sample.Infrastructure.Firebird.Configuration;
using WpfFactory.Sample.Infrastructure.Firebird.Connection;

namespace WpfFactory.Sample.Infrastructure.Firebird.Customers.V1;

public sealed class FirebirdCustomerRepository : ICustomerRepository
{
    private const string SelectNextCustomerCodeSql = "SELECT NEXT VALUE FOR GEN_CUSTOMER_V1_CODE FROM RDB$DATABASE";

    private const string TaxIdExistsSql = """
        SELECT 1
        FROM CUSTOMER_V1
        WHERE TAX_ID = @TAX_ID
          AND (@EXCLUDED_CUSTOMER_ID IS NULL OR ID <> CAST(@EXCLUDED_CUSTOMER_ID AS CHAR(16) CHARACTER SET OCTETS))
        ROWS 1
        """;

    private const string InsertCustomerSql = """
        INSERT INTO CUSTOMER_V1 (
            ID,
            VERSION,
            CUSTOMER_CODE,
            CUSTOMER_TYPE,
            IS_ACTIVE,
            DISPLAY_NAME,
            TAX_ID,
            LEGAL_NAME,
            TRADE_NAME,
            FIRST_NAME,
            LAST_NAME,
            FISCAL_ADDRESS_LINE1,
            FISCAL_ADDRESS_LINE2,
            FISCAL_POSTAL_CODE,
            FISCAL_CITY,
            FISCAL_PROVINCE,
            FISCAL_COUNTRY_CODE,
            BILLING_EMAIL,
            BILLING_PHONE,
            NOTES,
            CREATED_AT_UTC,
            UPDATED_AT_UTC,
            DEACTIVATED_AT_UTC
        ) VALUES (
            CAST(@ID AS CHAR(16) CHARACTER SET OCTETS),
            @VERSION,
            @CUSTOMER_CODE,
            @CUSTOMER_TYPE,
            @IS_ACTIVE,
            @DISPLAY_NAME,
            @TAX_ID,
            @LEGAL_NAME,
            @TRADE_NAME,
            @FIRST_NAME,
            @LAST_NAME,
            @FISCAL_ADDRESS_LINE1,
            @FISCAL_ADDRESS_LINE2,
            @FISCAL_POSTAL_CODE,
            @FISCAL_CITY,
            @FISCAL_PROVINCE,
            @FISCAL_COUNTRY_CODE,
            @BILLING_EMAIL,
            @BILLING_PHONE,
            @NOTES,
            @CREATED_AT_UTC,
            @UPDATED_AT_UTC,
            NULL
        )
        """;

    private const string UpdateCustomerSql = """
        UPDATE CUSTOMER_V1
        SET VERSION = VERSION + 1,
            CUSTOMER_TYPE = @CUSTOMER_TYPE,
            DISPLAY_NAME = @DISPLAY_NAME,
            TAX_ID = @TAX_ID,
            LEGAL_NAME = @LEGAL_NAME,
            TRADE_NAME = @TRADE_NAME,
            FIRST_NAME = @FIRST_NAME,
            LAST_NAME = @LAST_NAME,
            FISCAL_ADDRESS_LINE1 = @FISCAL_ADDRESS_LINE1,
            FISCAL_ADDRESS_LINE2 = @FISCAL_ADDRESS_LINE2,
            FISCAL_POSTAL_CODE = @FISCAL_POSTAL_CODE,
            FISCAL_CITY = @FISCAL_CITY,
            FISCAL_PROVINCE = @FISCAL_PROVINCE,
            FISCAL_COUNTRY_CODE = @FISCAL_COUNTRY_CODE,
            BILLING_EMAIL = @BILLING_EMAIL,
            BILLING_PHONE = @BILLING_PHONE,
            NOTES = @NOTES,
            UPDATED_AT_UTC = @UPDATED_AT_UTC
        WHERE ID = CAST(@ID AS CHAR(16) CHARACTER SET OCTETS)
          AND VERSION = @EXPECTED_VERSION
        """;

    private const string SelectCustomerByIdSql = """
        SELECT
            UUID_TO_CHAR(ID),
            VERSION,
            CUSTOMER_CODE,
            CUSTOMER_TYPE,
            IS_ACTIVE,
            DISPLAY_NAME,
            TAX_ID,
            LEGAL_NAME,
            TRADE_NAME,
            FIRST_NAME,
            LAST_NAME,
            FISCAL_ADDRESS_LINE1,
            FISCAL_ADDRESS_LINE2,
            FISCAL_POSTAL_CODE,
            FISCAL_CITY,
            FISCAL_PROVINCE,
            FISCAL_COUNTRY_CODE,
            BILLING_EMAIL,
            BILLING_PHONE,
            NOTES,
            CREATED_AT_UTC,
            UPDATED_AT_UTC,
            DEACTIVATED_AT_UTC
        FROM CUSTOMER_V1
        WHERE ID = CAST(@ID AS CHAR(16) CHARACTER SET OCTETS)
        """;

    private const string SelectCustomerContactsByCustomerIdSql = """
        SELECT
            UUID_TO_CHAR(ID),
            VERSION,
            IS_ACTIVE,
            FULL_NAME,
            ROLE,
            EMAIL,
            PHONE,
            MOBILE,
            IS_PRIMARY,
            NOTES,
            ORDER_NO,
            CREATED_AT_UTC,
            UPDATED_AT_UTC,
            DEACTIVATED_AT_UTC
        FROM CUSTOMER_CONTACT_V1
        WHERE CUSTOMER_ID = CAST(@CUSTOMER_ID AS CHAR(16) CHARACTER SET OCTETS)
        ORDER BY ORDER_NO, ID
        """;

    private const string CountSearchSql = """
        SELECT COUNT(*)
        FROM CUSTOMER_V1 c
        WHERE (@TERM IS NULL OR
               c.CUSTOMER_CODE COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI OR
               c.DISPLAY_NAME COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI OR
               c.TAX_ID COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI OR
               (c.LEGAL_NAME IS NOT NULL AND c.LEGAL_NAME COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI) OR
               (c.TRADE_NAME IS NOT NULL AND c.TRADE_NAME COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI) OR
               EXISTS (
                   SELECT 1
                   FROM CUSTOMER_CONTACT_V1 cc
                   WHERE cc.CUSTOMER_ID = c.ID
                     AND (
                       cc.FULL_NAME COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI OR
                       (cc.EMAIL IS NOT NULL AND cc.EMAIL COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI) OR
                       (cc.PHONE IS NOT NULL AND cc.PHONE COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI) OR
                       (cc.MOBILE IS NOT NULL AND cc.MOBILE COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI)
                     )
               ))
          AND (@CUSTOMER_TYPE IS NULL OR c.CUSTOMER_TYPE = @CUSTOMER_TYPE)
          AND (@IS_ACTIVE IS NULL OR c.IS_ACTIVE = @IS_ACTIVE)
        """;

    private const string SearchSql = """
        SELECT
            UUID_TO_CHAR(c.ID),
            c.VERSION,
            c.CUSTOMER_CODE,
            c.DISPLAY_NAME,
            c.CUSTOMER_TYPE,
            c.TAX_ID,
            c.IS_ACTIVE,
            pc.FULL_NAME,
            pc.PHONE,
            pc.EMAIL
        FROM CUSTOMER_V1 c
        LEFT JOIN CUSTOMER_CONTACT_V1 pc
            ON pc.CUSTOMER_ID = c.ID
           AND pc.IS_ACTIVE = 1
           AND pc.IS_PRIMARY = 1
        WHERE (@TERM IS NULL OR
               c.CUSTOMER_CODE COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI OR
               c.DISPLAY_NAME COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI OR
               c.TAX_ID COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI OR
               (c.LEGAL_NAME IS NOT NULL AND c.LEGAL_NAME COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI) OR
               (c.TRADE_NAME IS NOT NULL AND c.TRADE_NAME COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI) OR
               EXISTS (
                   SELECT 1
                   FROM CUSTOMER_CONTACT_V1 cc
                   WHERE cc.CUSTOMER_ID = c.ID
                     AND (
                       cc.FULL_NAME COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI OR
                       (cc.EMAIL IS NOT NULL AND cc.EMAIL COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI) OR
                       (cc.PHONE IS NOT NULL AND cc.PHONE COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI) OR
                       (cc.MOBILE IS NOT NULL AND cc.MOBILE COLLATE UNICODE_CI LIKE '%' || @TERM || '%' COLLATE UNICODE_CI)
                     )
               ))
          AND (@CUSTOMER_TYPE IS NULL OR c.CUSTOMER_TYPE = @CUSTOMER_TYPE)
          AND (@IS_ACTIVE IS NULL OR c.IS_ACTIVE = @IS_ACTIVE)
        ORDER BY c.DISPLAY_NAME COLLATE UNICODE_CI, c.CUSTOMER_CODE
        ROWS @ROW_START TO @ROW_END
        """;

    private const string BumpCustomerVersionSql = """
        UPDATE CUSTOMER_V1
        SET VERSION = VERSION + 1,
            UPDATED_AT_UTC = @UPDATED_AT_UTC
        WHERE ID = CAST(@CUSTOMER_ID AS CHAR(16) CHARACTER SET OCTETS)
          AND VERSION = @EXPECTED_VERSION
        """;

    private const string CustomerExistsSql = """
        SELECT 1
        FROM CUSTOMER_V1
        WHERE ID = CAST(@CUSTOMER_ID AS CHAR(16) CHARACTER SET OCTETS)
        ROWS 1
        """;

    private const string DeactivateCustomerSql = """
        UPDATE CUSTOMER_V1
        SET VERSION = VERSION + 1,
            IS_ACTIVE = 0,
            UPDATED_AT_UTC = @UPDATED_AT_UTC,
            DEACTIVATED_AT_UTC = @DEACTIVATED_AT_UTC
        WHERE ID = CAST(@CUSTOMER_ID AS CHAR(16) CHARACTER SET OCTETS)
          AND VERSION = @EXPECTED_VERSION
        """;

    private const string ReactivateCustomerSql = """
        UPDATE CUSTOMER_V1
        SET VERSION = VERSION + 1,
            IS_ACTIVE = 1,
            UPDATED_AT_UTC = @UPDATED_AT_UTC,
            DEACTIVATED_AT_UTC = NULL
        WHERE ID = CAST(@CUSTOMER_ID AS CHAR(16) CHARACTER SET OCTETS)
          AND VERSION = @EXPECTED_VERSION
        """;

    private const string ClearPrimaryContactsSql = """
        UPDATE CUSTOMER_CONTACT_V1
        SET IS_PRIMARY = 0,
            UPDATED_AT_UTC = @UPDATED_AT_UTC
        WHERE CUSTOMER_ID = CAST(@CUSTOMER_ID AS CHAR(16) CHARACTER SET OCTETS)
          AND IS_PRIMARY = 1
        """;

    private const string CountActivePrimaryContactsSql = """
        SELECT COUNT(*)
        FROM CUSTOMER_CONTACT_V1
        WHERE CUSTOMER_ID = CAST(@CUSTOMER_ID AS CHAR(16) CHARACTER SET OCTETS)
          AND IS_ACTIVE = 1
          AND IS_PRIMARY = 1
        """;

    private const string InsertContactSql = """
        INSERT INTO CUSTOMER_CONTACT_V1 (
            ID,
            CUSTOMER_ID,
            VERSION,
            IS_ACTIVE,
            FULL_NAME,
            ROLE,
            EMAIL,
            PHONE,
            MOBILE,
            IS_PRIMARY,
            NOTES,
            ORDER_NO,
            CREATED_AT_UTC,
            UPDATED_AT_UTC,
            DEACTIVATED_AT_UTC
        ) VALUES (
            CAST(@ID AS CHAR(16) CHARACTER SET OCTETS),
            CAST(@CUSTOMER_ID AS CHAR(16) CHARACTER SET OCTETS),
            @VERSION,
            @IS_ACTIVE,
            @FULL_NAME,
            @ROLE,
            @EMAIL,
            @PHONE,
            @MOBILE,
            @IS_PRIMARY,
            @NOTES,
            @ORDER_NO,
            @CREATED_AT_UTC,
            @UPDATED_AT_UTC,
            NULL
        )
        """;

    private const string UpdateContactSql = """
        UPDATE CUSTOMER_CONTACT_V1
        SET VERSION = VERSION + 1,
            FULL_NAME = @FULL_NAME,
            ROLE = @ROLE,
            EMAIL = @EMAIL,
            PHONE = @PHONE,
            MOBILE = @MOBILE,
            IS_PRIMARY = @IS_PRIMARY,
            NOTES = @NOTES,
            ORDER_NO = @ORDER_NO,
            UPDATED_AT_UTC = @UPDATED_AT_UTC
        WHERE ID = CAST(@CONTACT_ID AS CHAR(16) CHARACTER SET OCTETS)
          AND CUSTOMER_ID = CAST(@CUSTOMER_ID AS CHAR(16) CHARACTER SET OCTETS)
        """;

    private const string DeactivateContactSql = """
        UPDATE CUSTOMER_CONTACT_V1
        SET VERSION = VERSION + 1,
            IS_ACTIVE = 0,
            IS_PRIMARY = 0,
            UPDATED_AT_UTC = @UPDATED_AT_UTC,
            DEACTIVATED_AT_UTC = @DEACTIVATED_AT_UTC
        WHERE ID = CAST(@CONTACT_ID AS CHAR(16) CHARACTER SET OCTETS)
          AND CUSTOMER_ID = CAST(@CUSTOMER_ID AS CHAR(16) CHARACTER SET OCTETS)
          AND IS_ACTIVE = 1
        """;

    private const string ContactExistsSql = """
        SELECT 1
        FROM CUSTOMER_CONTACT_V1
        WHERE ID = CAST(@CONTACT_ID AS CHAR(16) CHARACTER SET OCTETS)
          AND CUSTOMER_ID = CAST(@CUSTOMER_ID AS CHAR(16) CHARACTER SET OCTETS)
        ROWS 1
        """;

    private const string SetPrimaryContactSql = """
        UPDATE CUSTOMER_CONTACT_V1
        SET VERSION = VERSION + 1,
            IS_PRIMARY = 1,
            UPDATED_AT_UTC = @UPDATED_AT_UTC
        WHERE ID = CAST(@CONTACT_ID AS CHAR(16) CHARACTER SET OCTETS)
          AND CUSTOMER_ID = CAST(@CUSTOMER_ID AS CHAR(16) CHARACTER SET OCTETS)
          AND IS_ACTIVE = 1
        """;

    private readonly FirebirdConnectionOptions _options;
    private readonly FirebirdDbConnectionFactory _connectionFactory;

    public FirebirdCustomerRepository(FirebirdConnectionOptions options)
        : this(options, new FirebirdDbConnectionFactory())
    {
    }

    internal FirebirdCustomerRepository(
        FirebirdConnectionOptions options,
        FirebirdDbConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(connectionFactory);

        FirebirdConnectionOptionsValidator.ValidateAndThrow(options);
        _options = options;
        _connectionFactory = connectionFactory;
    }

    public async Task<bool> TaxIdExistsAsync(
        string normalizedTaxId,
        Guid? excludedCustomerId = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(normalizedTaxId))
        {
            throw new ArgumentException("Tax ID is required.", nameof(normalizedTaxId));
        }

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = TaxIdExistsSql;
        AddParameter(command, "@TAX_ID", DbType.String, normalizedTaxId.Trim().ToUpperInvariant());
        AddParameter(command, "@EXCLUDED_CUSTOMER_ID", DbType.Guid, excludedCustomerId);
        var exists = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return exists is not null and not DBNull;
    }

    public async Task<CustomerCreateResult> CreateAsync(
        CustomerInputDto input,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(input);

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var now = DateTime.UtcNow;
            var customerId = Guid.NewGuid();
            var customerCode = await NextCustomerCodeAsync(connection, transaction, cancellationToken).ConfigureAwait(false);

            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = InsertCustomerSql;
            AddParameter(command, "@ID", DbType.Guid, customerId);
            AddParameter(command, "@VERSION", DbType.Int64, 1L);
            AddParameter(command, "@CUSTOMER_CODE", DbType.String, customerCode);
            AddParameter(command, "@CUSTOMER_TYPE", DbType.Int16, (short)input.CustomerType);
            AddParameter(command, "@IS_ACTIVE", DbType.Int16, 1);
            AddParameter(command, "@DISPLAY_NAME", DbType.String, NormalizeRequired(input.DisplayName));
            AddParameter(command, "@TAX_ID", DbType.String, NormalizeRequired(input.TaxId).ToUpperInvariant());
            AddParameter(command, "@LEGAL_NAME", DbType.String, NormalizeOptional(input.LegalName));
            AddParameter(command, "@TRADE_NAME", DbType.String, NormalizeOptional(input.TradeName));
            AddParameter(command, "@FIRST_NAME", DbType.String, NormalizeOptional(input.FirstName));
            AddParameter(command, "@LAST_NAME", DbType.String, NormalizeOptional(input.LastName));
            AddParameter(command, "@FISCAL_ADDRESS_LINE1", DbType.String, NormalizeRequired(input.FiscalAddressLine1));
            AddParameter(command, "@FISCAL_ADDRESS_LINE2", DbType.String, NormalizeOptional(input.FiscalAddressLine2));
            AddParameter(command, "@FISCAL_POSTAL_CODE", DbType.String, NormalizeRequired(input.FiscalPostalCode));
            AddParameter(command, "@FISCAL_CITY", DbType.String, NormalizeRequired(input.FiscalCity));
            AddParameter(command, "@FISCAL_PROVINCE", DbType.String, NormalizeRequired(input.FiscalProvince));
            AddParameter(command, "@FISCAL_COUNTRY_CODE", DbType.String, NormalizeRequired(input.FiscalCountryCode).ToUpperInvariant());
            AddParameter(command, "@BILLING_EMAIL", DbType.String, NormalizeOptional(input.BillingEmail));
            AddParameter(command, "@BILLING_PHONE", DbType.String, NormalizeOptional(input.BillingPhone));
            AddParameter(command, "@NOTES", DbType.String, NormalizeOptional(input.Notes));
            AddParameter(command, "@CREATED_AT_UTC", DbType.DateTime, now);
            AddParameter(command, "@UPDATED_AT_UTC", DbType.DateTime, now);

            _ = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return CustomerCreateResult.Success;
        }
        catch (FbException exception) when (IsUniqueConstraintViolation(exception, "UX_CUSTOMER_V1_TAX_ID"))
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            return CustomerCreateResult.DuplicateTaxId;
        }
        catch (FbException exception) when (IsUniqueConstraintViolation(exception, "UX_CUSTOMER_V1_CODE"))
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            return CustomerCreateResult.DuplicateCode;
        }
        catch
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<CustomerUpdateResult> UpdateAsync(
        Guid customerId,
        long expectedVersion,
        CustomerInputDto input,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(input);

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = UpdateCustomerSql;
            AddParameter(command, "@ID", DbType.Guid, customerId);
            AddParameter(command, "@EXPECTED_VERSION", DbType.Int64, expectedVersion);
            AddParameter(command, "@CUSTOMER_TYPE", DbType.Int16, (short)input.CustomerType);
            AddParameter(command, "@DISPLAY_NAME", DbType.String, NormalizeRequired(input.DisplayName));
            AddParameter(command, "@TAX_ID", DbType.String, NormalizeRequired(input.TaxId).ToUpperInvariant());
            AddParameter(command, "@LEGAL_NAME", DbType.String, NormalizeOptional(input.LegalName));
            AddParameter(command, "@TRADE_NAME", DbType.String, NormalizeOptional(input.TradeName));
            AddParameter(command, "@FIRST_NAME", DbType.String, NormalizeOptional(input.FirstName));
            AddParameter(command, "@LAST_NAME", DbType.String, NormalizeOptional(input.LastName));
            AddParameter(command, "@FISCAL_ADDRESS_LINE1", DbType.String, NormalizeRequired(input.FiscalAddressLine1));
            AddParameter(command, "@FISCAL_ADDRESS_LINE2", DbType.String, NormalizeOptional(input.FiscalAddressLine2));
            AddParameter(command, "@FISCAL_POSTAL_CODE", DbType.String, NormalizeRequired(input.FiscalPostalCode));
            AddParameter(command, "@FISCAL_CITY", DbType.String, NormalizeRequired(input.FiscalCity));
            AddParameter(command, "@FISCAL_PROVINCE", DbType.String, NormalizeRequired(input.FiscalProvince));
            AddParameter(command, "@FISCAL_COUNTRY_CODE", DbType.String, NormalizeRequired(input.FiscalCountryCode).ToUpperInvariant());
            AddParameter(command, "@BILLING_EMAIL", DbType.String, NormalizeOptional(input.BillingEmail));
            AddParameter(command, "@BILLING_PHONE", DbType.String, NormalizeOptional(input.BillingPhone));
            AddParameter(command, "@NOTES", DbType.String, NormalizeOptional(input.Notes));
            AddParameter(command, "@UPDATED_AT_UTC", DbType.DateTime, DateTime.UtcNow);

            var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (affectedRows == 1)
            {
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return CustomerUpdateResult.Success;
            }

            var exists = await CustomerExistsAsync(connection, transaction, customerId, cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return exists
                ? CustomerUpdateResult.ConcurrencyConflict
                : CustomerUpdateResult.CustomerNotFound;
        }
        catch (FbException exception) when (IsUniqueConstraintViolation(exception, "UX_CUSTOMER_V1_TAX_ID"))
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            return CustomerUpdateResult.DuplicateTaxId;
        }
        catch
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<CustomerDetailDto?> GetByIdAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        CustomerDetailDto? detail;
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = SelectCustomerByIdSql;
            AddParameter(command, "@ID", DbType.Guid, customerId);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            detail = MapCustomer(reader, []);
        }

        var contacts = new List<CustomerContactDetailDto>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = SelectCustomerContactsByCustomerIdSql;
            AddParameter(command, "@CUSTOMER_ID", DbType.Guid, customerId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                contacts.Add(MapContact(reader));
            }
        }

        return detail with { Contacts = contacts };
    }

    public async Task<PagedResultDto<CustomerListItemDto>> SearchAsync(
        CustomerSearchCriteriaDto criteria,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(criteria);

        var normalizedTerm = string.IsNullOrWhiteSpace(criteria.Term) ? null : criteria.Term.Trim();
        var rowStart = ((criteria.Page - 1) * criteria.PageSize) + 1;
        var rowEnd = rowStart + criteria.PageSize - 1;

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        var totalCount = await CountAsync(connection, normalizedTerm, criteria, cancellationToken).ConfigureAwait(false);
        var items = new List<CustomerListItemDto>(criteria.PageSize);

        await using var command = connection.CreateCommand();
        command.CommandText = SearchSql;
        AddSearchParameters(command, normalizedTerm, criteria);
        AddParameter(command, "@ROW_START", DbType.Int32, rowStart);
        AddParameter(command, "@ROW_END", DbType.Int32, rowEnd);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(new CustomerListItemDto(
                Guid.Parse(reader.GetString(0)),
                reader.GetInt64(1),
                reader.GetString(2),
                reader.GetString(3),
                (CustomerType)reader.GetInt16(4),
                reader.GetString(5),
                reader.GetInt16(6) == 1,
                reader.IsDBNull(7) ? null : reader.GetString(7),
                reader.IsDBNull(8) ? null : reader.GetString(8),
                reader.IsDBNull(9) ? null : reader.GetString(9)));
        }

        return new PagedResultDto<CustomerListItemDto>(items, totalCount, criteria.Page, criteria.PageSize);
    }

    public Task<CustomerMutationResult> DeactivateAsync(
        Guid customerId,
        long expectedVersion,
        CancellationToken cancellationToken = default)
    {
        return ChangeCustomerActivationAsync(
            customerId,
            expectedVersion,
            deactivate: true,
            cancellationToken);
    }

    public Task<CustomerMutationResult> ReactivateAsync(
        Guid customerId,
        long expectedVersion,
        CancellationToken cancellationToken = default)
    {
        return ChangeCustomerActivationAsync(
            customerId,
            expectedVersion,
            deactivate: false,
            cancellationToken);
    }

    public async Task<CustomerMutationResult> AddContactAsync(
        Guid customerId,
        long expectedVersion,
        CustomerContactInputDto input,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(input);

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var bumpResult = await TryBumpCustomerVersionAsync(
                connection,
                transaction,
                customerId,
                expectedVersion,
                cancellationToken).ConfigureAwait(false);
            if (bumpResult is not null)
            {
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return bumpResult.Value;
            }

            var now = DateTime.UtcNow;
            var isPrimary = input.IsPrimary;
            if (isPrimary)
            {
                await ClearPrimaryContactsAsync(connection, transaction, customerId, now, cancellationToken)
                    .ConfigureAwait(false);
            }
            else
            {
                var activePrimaryCount = await CountActivePrimaryContactsAsync(connection, transaction, customerId, cancellationToken)
                    .ConfigureAwait(false);
                if (activePrimaryCount == 0)
                {
                    isPrimary = true;
                }
            }

            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = InsertContactSql;
            AddParameter(command, "@ID", DbType.Guid, Guid.NewGuid());
            AddParameter(command, "@CUSTOMER_ID", DbType.Guid, customerId);
            AddParameter(command, "@VERSION", DbType.Int64, 1L);
            AddParameter(command, "@IS_ACTIVE", DbType.Int16, 1);
            AddParameter(command, "@FULL_NAME", DbType.String, NormalizeRequired(input.FullName));
            AddParameter(command, "@ROLE", DbType.String, NormalizeOptional(input.Role));
            AddParameter(command, "@EMAIL", DbType.String, NormalizeOptional(input.Email));
            AddParameter(command, "@PHONE", DbType.String, NormalizeOptional(input.Phone));
            AddParameter(command, "@MOBILE", DbType.String, NormalizeOptional(input.Mobile));
            AddParameter(command, "@IS_PRIMARY", DbType.Int16, isPrimary ? 1 : 0);
            AddParameter(command, "@NOTES", DbType.String, NormalizeOptional(input.Notes));
            AddParameter(command, "@ORDER_NO", DbType.Int16, input.OrderNo);
            AddParameter(command, "@CREATED_AT_UTC", DbType.DateTime, now);
            AddParameter(command, "@UPDATED_AT_UTC", DbType.DateTime, now);
            _ = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return CustomerMutationResult.Success;
        }
        catch
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<CustomerMutationResult> UpdateContactAsync(
        Guid customerId,
        Guid contactId,
        long expectedVersion,
        CustomerContactInputDto input,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(input);

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var bumpResult = await TryBumpCustomerVersionAsync(
                connection,
                transaction,
                customerId,
                expectedVersion,
                cancellationToken).ConfigureAwait(false);
            if (bumpResult is not null)
            {
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return bumpResult.Value;
            }

            var now = DateTime.UtcNow;
            if (input.IsPrimary)
            {
                await ClearPrimaryContactsAsync(connection, transaction, customerId, now, cancellationToken)
                    .ConfigureAwait(false);
            }

            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = UpdateContactSql;
            AddParameter(command, "@CONTACT_ID", DbType.Guid, contactId);
            AddParameter(command, "@CUSTOMER_ID", DbType.Guid, customerId);
            AddParameter(command, "@FULL_NAME", DbType.String, NormalizeRequired(input.FullName));
            AddParameter(command, "@ROLE", DbType.String, NormalizeOptional(input.Role));
            AddParameter(command, "@EMAIL", DbType.String, NormalizeOptional(input.Email));
            AddParameter(command, "@PHONE", DbType.String, NormalizeOptional(input.Phone));
            AddParameter(command, "@MOBILE", DbType.String, NormalizeOptional(input.Mobile));
            AddParameter(command, "@IS_PRIMARY", DbType.Int16, input.IsPrimary ? 1 : 0);
            AddParameter(command, "@NOTES", DbType.String, NormalizeOptional(input.Notes));
            AddParameter(command, "@ORDER_NO", DbType.Int16, input.OrderNo);
            AddParameter(command, "@UPDATED_AT_UTC", DbType.DateTime, now);

            var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (affectedRows != 1)
            {
                await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                return CustomerMutationResult.ContactNotFound;
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return CustomerMutationResult.Success;
        }
        catch
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<CustomerMutationResult> DeactivateContactAsync(
        Guid customerId,
        Guid contactId,
        long expectedVersion,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var bumpResult = await TryBumpCustomerVersionAsync(
                connection,
                transaction,
                customerId,
                expectedVersion,
                cancellationToken).ConfigureAwait(false);
            if (bumpResult is not null)
            {
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return bumpResult.Value;
            }

            var now = DateTime.UtcNow;
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = DeactivateContactSql;
            AddParameter(command, "@CONTACT_ID", DbType.Guid, contactId);
            AddParameter(command, "@CUSTOMER_ID", DbType.Guid, customerId);
            AddParameter(command, "@UPDATED_AT_UTC", DbType.DateTime, now);
            AddParameter(command, "@DEACTIVATED_AT_UTC", DbType.DateTime, now);
            var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (affectedRows != 1)
            {
                var contactExists = await ContactExistsAsync(connection, transaction, customerId, contactId, cancellationToken)
                    .ConfigureAwait(false);
                if (!contactExists)
                {
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    return CustomerMutationResult.ContactNotFound;
                }
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return CustomerMutationResult.Success;
        }
        catch
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<CustomerMutationResult> SetPrimaryContactAsync(
        Guid customerId,
        Guid contactId,
        long expectedVersion,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var bumpResult = await TryBumpCustomerVersionAsync(
                connection,
                transaction,
                customerId,
                expectedVersion,
                cancellationToken).ConfigureAwait(false);
            if (bumpResult is not null)
            {
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return bumpResult.Value;
            }

            var now = DateTime.UtcNow;
            await ClearPrimaryContactsAsync(connection, transaction, customerId, now, cancellationToken).ConfigureAwait(false);

            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = SetPrimaryContactSql;
            AddParameter(command, "@CONTACT_ID", DbType.Guid, contactId);
            AddParameter(command, "@CUSTOMER_ID", DbType.Guid, customerId);
            AddParameter(command, "@UPDATED_AT_UTC", DbType.DateTime, now);
            var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (affectedRows != 1)
            {
                await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                return CustomerMutationResult.ContactNotFound;
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return CustomerMutationResult.Success;
        }
        catch
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    private async Task<CustomerMutationResult> ChangeCustomerActivationAsync(
        Guid customerId,
        long expectedVersion,
        bool deactivate,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var connection = _connectionFactory.Create(_options);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = deactivate ? DeactivateCustomerSql : ReactivateCustomerSql;
            AddParameter(command, "@CUSTOMER_ID", DbType.Guid, customerId);
            AddParameter(command, "@EXPECTED_VERSION", DbType.Int64, expectedVersion);
            AddParameter(command, "@UPDATED_AT_UTC", DbType.DateTime, DateTime.UtcNow);
            if (deactivate)
            {
                AddParameter(command, "@DEACTIVATED_AT_UTC", DbType.DateTime, DateTime.UtcNow);
            }

            var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (affectedRows == 1)
            {
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return CustomerMutationResult.Success;
            }

            var exists = await CustomerExistsAsync(connection, transaction, customerId, cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return exists
                ? CustomerMutationResult.ConcurrencyConflict
                : CustomerMutationResult.CustomerNotFound;
        }
        catch
        {
            await TryRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    private async Task<int> CountAsync(
        DbConnection connection,
        string? normalizedTerm,
        CustomerSearchCriteriaDto criteria,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = CountSearchSql;
        AddSearchParameters(command, normalizedTerm, criteria);
        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(scalar);
    }

    private static void AddSearchParameters(
        DbCommand command,
        string? normalizedTerm,
        CustomerSearchCriteriaDto criteria)
    {
        AddParameter(command, "@TERM", DbType.String, normalizedTerm);
        AddParameter(command, "@CUSTOMER_TYPE", DbType.Int16, criteria.CustomerType is null ? null : (short)criteria.CustomerType.Value);
        AddParameter(command, "@IS_ACTIVE", DbType.Int16, criteria.IsActive is null ? null : (criteria.IsActive.Value ? 1 : 0));
    }

    private static CustomerDetailDto MapCustomer(DbDataReader reader, IReadOnlyList<CustomerContactDetailDto> contacts)
    {
        return new CustomerDetailDto(
            Guid.Parse(reader.GetString(0)),
            reader.GetInt64(1),
            reader.GetString(2),
            (CustomerType)reader.GetInt16(3),
            reader.GetInt16(4) == 1,
            reader.GetString(5),
            reader.GetString(6),
            reader.IsDBNull(7) ? null : reader.GetString(7),
            reader.IsDBNull(8) ? null : reader.GetString(8),
            reader.IsDBNull(9) ? null : reader.GetString(9),
            reader.IsDBNull(10) ? null : reader.GetString(10),
            reader.GetString(11),
            reader.IsDBNull(12) ? null : reader.GetString(12),
            reader.GetString(13),
            reader.GetString(14),
            reader.GetString(15),
            reader.GetString(16),
            reader.IsDBNull(17) ? null : reader.GetString(17),
            reader.IsDBNull(18) ? null : reader.GetString(18),
            reader.IsDBNull(19) ? null : reader.GetString(19),
            reader.GetDateTime(20),
            reader.GetDateTime(21),
            reader.IsDBNull(22) ? null : reader.GetDateTime(22),
            contacts);
    }

    private static CustomerContactDetailDto MapContact(DbDataReader reader)
    {
        return new CustomerContactDetailDto(
            Guid.Parse(reader.GetString(0)),
            reader.GetInt64(1),
            reader.GetInt16(2) == 1,
            reader.GetString(3),
            reader.IsDBNull(4) ? null : reader.GetString(4),
            reader.IsDBNull(5) ? null : reader.GetString(5),
            reader.IsDBNull(6) ? null : reader.GetString(6),
            reader.IsDBNull(7) ? null : reader.GetString(7),
            reader.GetInt16(8) == 1,
            reader.IsDBNull(9) ? null : reader.GetString(9),
            reader.GetInt16(10),
            reader.GetDateTime(11),
            reader.GetDateTime(12),
            reader.IsDBNull(13) ? null : reader.GetDateTime(13));
    }

    private static string NormalizeRequired(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", nameof(value));
        }

        return value.Trim();
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static async Task TryRollbackAsync(DbTransaction transaction, CancellationToken cancellationToken)
    {
        try
        {
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // Preserve original failure.
        }
    }

    private static DbParameter AddParameter(DbCommand command, string name, DbType dbType, object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.DbType = dbType;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
        return parameter;
    }

    private static bool IsUniqueConstraintViolation(FbException exception, string indexName)
    {
        if (exception.ErrorCode is not (335544665 or -803))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(exception.Message) &&
            exception.Message.Contains(indexName, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (exception.Errors is null)
        {
            return false;
        }

        return exception.Errors.Cast<FbError>().Any(error =>
            error.Number is 335544665 or -803 &&
            !string.IsNullOrWhiteSpace(error.Message) &&
            error.Message.Contains(indexName, StringComparison.OrdinalIgnoreCase));
    }

    private static async Task<bool> CustomerExistsAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = CustomerExistsSql;
        AddParameter(command, "@CUSTOMER_ID", DbType.Guid, customerId);
        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return scalar is not null and not DBNull;
    }

    private static async Task<bool> ContactExistsAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid customerId,
        Guid contactId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = ContactExistsSql;
        AddParameter(command, "@CUSTOMER_ID", DbType.Guid, customerId);
        AddParameter(command, "@CONTACT_ID", DbType.Guid, contactId);
        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return scalar is not null and not DBNull;
    }

    private async Task<string> NextCustomerCodeAsync(
        DbConnection connection,
        DbTransaction transaction,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = SelectNextCustomerCodeSql;
        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("Failed to generate customer code.");

        var value = Convert.ToInt64(scalar);
        if (value is < 1 or > 99_999_999)
        {
            throw new InvalidOperationException("Customer code sequence value is out of range.");
        }

        return $"CLI-{value:00000000}";
    }

    private static async Task<CustomerMutationResult?> TryBumpCustomerVersionAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid customerId,
        long expectedVersion,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = BumpCustomerVersionSql;
        AddParameter(command, "@CUSTOMER_ID", DbType.Guid, customerId);
        AddParameter(command, "@EXPECTED_VERSION", DbType.Int64, expectedVersion);
        AddParameter(command, "@UPDATED_AT_UTC", DbType.DateTime, DateTime.UtcNow);
        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        if (affectedRows == 1)
        {
            return null;
        }

        var exists = await CustomerExistsAsync(connection, transaction, customerId, cancellationToken).ConfigureAwait(false);
        return exists
            ? CustomerMutationResult.ConcurrencyConflict
            : CustomerMutationResult.CustomerNotFound;
    }

    private static async Task<int> CountActivePrimaryContactsAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid customerId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = CountActivePrimaryContactsSql;
        AddParameter(command, "@CUSTOMER_ID", DbType.Guid, customerId);
        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(scalar);
    }

    private static async Task ClearPrimaryContactsAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid customerId,
        DateTime updatedAtUtc,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = ClearPrimaryContactsSql;
        AddParameter(command, "@CUSTOMER_ID", DbType.Guid, customerId);
        AddParameter(command, "@UPDATED_AT_UTC", DbType.DateTime, updatedAtUtc);
        _ = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
