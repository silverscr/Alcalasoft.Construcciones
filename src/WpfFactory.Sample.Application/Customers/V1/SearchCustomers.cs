namespace WpfFactory.Sample.Customers.V1.Application;

public sealed class SearchCustomers
{
    private readonly ICustomerRepository _repository;

    public SearchCustomers(ICustomerRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public async Task<PagedResultDto<CustomerListItemDto>> ExecuteAsync(
        CustomerSearchCriteriaDto criteria,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(criteria);
        if (criteria.Page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(criteria.Page), "Page must be greater than zero.");
        }

        if (criteria.PageSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(criteria.PageSize), "Page size must be greater than zero.");
        }

        var normalized = criteria with
        {
            Term = string.IsNullOrWhiteSpace(criteria.Term) ? null : criteria.Term.Trim()
        };
        return await _repository.SearchAsync(normalized, cancellationToken).ConfigureAwait(false);
    }
}
