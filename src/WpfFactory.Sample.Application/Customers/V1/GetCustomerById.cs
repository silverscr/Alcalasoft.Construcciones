namespace WpfFactory.Sample.Customers.V1.Application;

public sealed class GetCustomerById
{
    private readonly ICustomerRepository _repository;

    public GetCustomerById(ICustomerRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public async Task<CustomerOperationResult> ExecuteAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (customerId == Guid.Empty)
        {
            return CustomerOperationResult.Invalid(nameof(customerId));
        }

        var customer = await _repository.GetByIdAsync(customerId, cancellationToken).ConfigureAwait(false);
        return customer is null
            ? CustomerOperationResult.CustomerNotFound()
            : CustomerOperationResult.Success(customer);
    }
}
