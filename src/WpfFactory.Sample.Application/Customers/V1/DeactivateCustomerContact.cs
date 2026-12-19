namespace WpfFactory.Sample.Customers.V1.Application;

public sealed class DeactivateCustomerContact
{
    private readonly ICustomerRepository _repository;

    public DeactivateCustomerContact(ICustomerRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public async Task<CustomerOperationResult> ExecuteAsync(
        Guid customerId,
        Guid contactId,
        long expectedVersion,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (customerId == Guid.Empty)
        {
            return CustomerOperationResult.Invalid(nameof(customerId));
        }

        if (contactId == Guid.Empty)
        {
            return CustomerOperationResult.Invalid(nameof(contactId));
        }

        if (expectedVersion < 1)
        {
            return CustomerOperationResult.Invalid(nameof(expectedVersion));
        }

        var result = await _repository.DeactivateContactAsync(
                customerId,
                contactId,
                expectedVersion,
                cancellationToken)
            .ConfigureAwait(false);
        return result switch
        {
            CustomerMutationResult.Success => CustomerOperationResult.Success(),
            CustomerMutationResult.CustomerNotFound => CustomerOperationResult.CustomerNotFound(),
            CustomerMutationResult.ContactNotFound => CustomerOperationResult.ContactNotFound(),
            CustomerMutationResult.ConcurrencyConflict => CustomerOperationResult.ConcurrencyConflict(),
            _ => throw new InvalidOperationException("The repository returned an unknown deactivate-contact result.")
        };
    }
}
