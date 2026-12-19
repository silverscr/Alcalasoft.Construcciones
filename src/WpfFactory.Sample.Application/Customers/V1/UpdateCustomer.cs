namespace WpfFactory.Sample.Customers.V1.Application;

public sealed class UpdateCustomer
{
    private readonly ICustomerRepository _repository;

    public UpdateCustomer(ICustomerRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public async Task<CustomerOperationResult> ExecuteAsync(
        Guid customerId,
        long expectedVersion,
        CustomerInputDto input,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(input);
        if (customerId == Guid.Empty)
        {
            return CustomerOperationResult.Invalid(nameof(customerId));
        }

        if (expectedVersion < 1)
        {
            return CustomerOperationResult.Invalid(nameof(expectedVersion));
        }

        var (normalizedTaxId, validationError) = CustomerInputValidation.ValidateCustomerInput(input);
        if (validationError is not null)
        {
            return validationError;
        }

        if (await _repository.TaxIdExistsAsync(normalizedTaxId, customerId, cancellationToken).ConfigureAwait(false))
        {
            return CustomerOperationResult.DuplicateTaxId();
        }

        var result = await _repository.UpdateAsync(customerId, expectedVersion, input, cancellationToken)
            .ConfigureAwait(false);
        return result switch
        {
            CustomerUpdateResult.Success => CustomerOperationResult.Success(),
            CustomerUpdateResult.CustomerNotFound => CustomerOperationResult.CustomerNotFound(),
            CustomerUpdateResult.DuplicateTaxId => CustomerOperationResult.DuplicateTaxId(),
            CustomerUpdateResult.ConcurrencyConflict => CustomerOperationResult.ConcurrencyConflict(),
            _ => throw new InvalidOperationException("The repository returned an unknown update result.")
        };
    }
}
