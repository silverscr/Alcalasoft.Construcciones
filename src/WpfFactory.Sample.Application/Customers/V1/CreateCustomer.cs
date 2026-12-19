namespace WpfFactory.Sample.Customers.V1.Application;

public sealed class CreateCustomer
{
    private readonly ICustomerRepository _repository;

    public CreateCustomer(ICustomerRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public async Task<CustomerOperationResult> ExecuteAsync(
        CustomerInputDto input,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(input);

        var (normalizedTaxId, validationError) = CustomerInputValidation.ValidateCustomerInput(input);
        if (validationError is not null)
        {
            return validationError;
        }

        if (await _repository.TaxIdExistsAsync(normalizedTaxId, null, cancellationToken).ConfigureAwait(false))
        {
            return CustomerOperationResult.DuplicateTaxId();
        }

        var result = await _repository.CreateAsync(input, cancellationToken).ConfigureAwait(false);
        return result switch
        {
            CustomerCreateResult.Success => CustomerOperationResult.Success(),
            CustomerCreateResult.DuplicateTaxId => CustomerOperationResult.DuplicateTaxId(),
            CustomerCreateResult.DuplicateCode => CustomerOperationResult.DuplicateCode(),
            _ => throw new InvalidOperationException("The repository returned an unknown create result.")
        };
    }
}
