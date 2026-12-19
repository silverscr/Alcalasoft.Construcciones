namespace WpfFactory.Sample.Customers.V1.Application;

public sealed class ReactivateCustomer
{
    private readonly ICustomerRepository _repository;

    public ReactivateCustomer(ICustomerRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public async Task<CustomerOperationResult> ExecuteAsync(
        Guid customerId,
        long expectedVersion,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (customerId == Guid.Empty)
        {
            return CustomerOperationResult.Invalid(nameof(customerId));
        }

        if (expectedVersion < 1)
        {
            return CustomerOperationResult.Invalid(nameof(expectedVersion));
        }

        var result = await _repository.ReactivateAsync(customerId, expectedVersion, cancellationToken)
            .ConfigureAwait(false);
        return result switch
        {
            CustomerMutationResult.Success => CustomerOperationResult.Success(),
            CustomerMutationResult.CustomerNotFound => CustomerOperationResult.CustomerNotFound(),
            CustomerMutationResult.ConcurrencyConflict => CustomerOperationResult.ConcurrencyConflict(),
            CustomerMutationResult.ContactNotFound => CustomerOperationResult.ContactNotFound(),
            _ => throw new InvalidOperationException("The repository returned an unknown reactivate result.")
        };
    }
}
