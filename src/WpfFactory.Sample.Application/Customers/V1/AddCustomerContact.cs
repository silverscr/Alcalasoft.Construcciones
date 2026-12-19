namespace WpfFactory.Sample.Customers.V1.Application;

public sealed class AddCustomerContact
{
    private readonly ICustomerRepository _repository;

    public AddCustomerContact(ICustomerRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public async Task<CustomerOperationResult> ExecuteAsync(
        Guid customerId,
        long expectedVersion,
        CustomerContactInputDto input,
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

        var validationError = CustomerInputValidation.ValidateContactInput(input);
        if (validationError is not null)
        {
            return validationError;
        }

        var result = await _repository.AddContactAsync(customerId, expectedVersion, input, cancellationToken)
            .ConfigureAwait(false);
        return result switch
        {
            CustomerMutationResult.Success => CustomerOperationResult.Success(),
            CustomerMutationResult.CustomerNotFound => CustomerOperationResult.CustomerNotFound(),
            CustomerMutationResult.ContactNotFound => CustomerOperationResult.ContactNotFound(),
            CustomerMutationResult.ConcurrencyConflict => CustomerOperationResult.ConcurrencyConflict(),
            _ => throw new InvalidOperationException("The repository returned an unknown add-contact result.")
        };
    }
}
