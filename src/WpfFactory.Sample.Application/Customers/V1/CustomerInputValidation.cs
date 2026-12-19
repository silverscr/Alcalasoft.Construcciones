using WpfFactory.Sample.Domain.Customers.V1;

namespace WpfFactory.Sample.Customers.V1.Application;

internal static class CustomerInputValidation
{
    public static (string NormalizedTaxId, CustomerOperationResult? Error) ValidateCustomerInput(CustomerInputDto input)
    {
        ArgumentNullException.ThrowIfNull(input);

        try
        {
            _ = string.IsNullOrWhiteSpace(input.DisplayName)
                ? throw new ArgumentException("Display name is required.", nameof(input.DisplayName))
                : input.DisplayName.Trim();
            var taxId = TaxId.Create(input.TaxId);
            _ = PostalAddress.Create(
                input.FiscalAddressLine1,
                input.FiscalAddressLine2,
                input.FiscalPostalCode,
                input.FiscalCity,
                input.FiscalProvince,
                input.FiscalCountryCode);

            if (!string.IsNullOrWhiteSpace(input.BillingEmail))
            {
                _ = EmailAddress.Create(input.BillingEmail);
            }

            if (!string.IsNullOrWhiteSpace(input.BillingPhone))
            {
                _ = PhoneNumber.Create(input.BillingPhone);
            }

            if (input.CustomerType == CustomerType.Company)
            {
                if (string.IsNullOrWhiteSpace(input.LegalName))
                {
                    return (taxId.Value, CustomerOperationResult.Invalid(nameof(input.LegalName)));
                }
            }
            else if (input.CustomerType == CustomerType.Individual)
            {
                if (string.IsNullOrWhiteSpace(input.FirstName))
                {
                    return (taxId.Value, CustomerOperationResult.Invalid(nameof(input.FirstName)));
                }

                if (string.IsNullOrWhiteSpace(input.LastName))
                {
                    return (taxId.Value, CustomerOperationResult.Invalid(nameof(input.LastName)));
                }
            }

            return (taxId.Value, null);
        }
        catch (ArgumentException exception)
        {
            var field = exception.ParamName switch
            {
                "value" when string.IsNullOrWhiteSpace(input.TaxId) => nameof(input.TaxId),
                "value" when !string.IsNullOrWhiteSpace(input.BillingEmail) => nameof(input.BillingEmail),
                "value" when !string.IsNullOrWhiteSpace(input.BillingPhone) => nameof(input.BillingPhone),
                "line1" => nameof(input.FiscalAddressLine1),
                "line2" => nameof(input.FiscalAddressLine2),
                "postalCode" => nameof(input.FiscalPostalCode),
                "city" => nameof(input.FiscalCity),
                "province" => nameof(input.FiscalProvince),
                "countryCode" => nameof(input.FiscalCountryCode),
                nameof(input.DisplayName) => nameof(input.DisplayName),
                _ => exception.ParamName ?? nameof(CustomerInputDto)
            };

            return (string.Empty, CustomerOperationResult.Invalid(field));
        }
    }

    public static CustomerOperationResult? ValidateContactInput(CustomerContactInputDto input)
    {
        ArgumentNullException.ThrowIfNull(input);
        try
        {
            _ = CustomerContact.Create(
                Guid.NewGuid(),
                input.FullName,
                input.Role,
                string.IsNullOrWhiteSpace(input.Email) ? null : EmailAddress.Create(input.Email),
                string.IsNullOrWhiteSpace(input.Phone) ? null : PhoneNumber.Create(input.Phone),
                string.IsNullOrWhiteSpace(input.Mobile) ? null : PhoneNumber.Create(input.Mobile),
                input.IsPrimary,
                input.Notes,
                input.OrderNo,
                DateTime.UtcNow);
            return null;
        }
        catch (ArgumentException exception)
        {
            var field = exception.ParamName switch
            {
                "fullName" => nameof(input.FullName),
                "Email" => nameof(input.Email),
                "value" when !string.IsNullOrWhiteSpace(input.Email) => nameof(input.Email),
                "value" when !string.IsNullOrWhiteSpace(input.Phone) => nameof(input.Phone),
                "value" when !string.IsNullOrWhiteSpace(input.Mobile) => nameof(input.Mobile),
                "orderNo" => nameof(input.OrderNo),
                _ => exception.ParamName ?? nameof(CustomerContactInputDto)
            };
            return CustomerOperationResult.Invalid(field);
        }
    }
}
