using WpfFactory.Sample.Domain.Customers.V1;
using Xunit;

namespace WpfFactory.Sample.Domain.Tests.Customers.V1;

public sealed class CustomerV1Tests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("ab")]
    public void Create_WithInvalidDisplayName_Throws(string? displayName)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            CreateIndividual(displayName: displayName));

        Assert.Equal("displayName", exception.ParamName);
    }

    [Fact]
    public void Create_WithMissingTaxId_Throws()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            TaxId.Create(" "));

        Assert.Equal("value", exception.ParamName);
    }

    [Theory]
    [InlineData("A123")]
    [InlineData("12345678A")]
    [InlineData("B1234567X")]
    [InlineData("Z1234")]
    public void Create_WithInvalidTaxId_Throws(string taxId)
    {
        var exception = Assert.Throws<ArgumentException>(() => TaxId.Create(taxId));

        Assert.Equal("value", exception.ParamName);
    }

    [Fact]
    public void Create_CompanyWithoutLegalName_Throws()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            Customer.Create(
                CustomerCode.Create("CLI-00000001"),
                CustomerType.Company,
                "Cliente Empresa",
                TaxId.Create("12345678Z"),
                legalName: null,
                tradeName: null,
                firstName: null,
                lastName: null,
                fiscalAddress: CreateAddress("28001"),
                billingEmail: null,
                billingPhone: null,
                notes: null,
                utcNow: UtcNow));

        Assert.Equal("LegalName", exception.ParamName);
    }

    [Theory]
    [InlineData(null, "García")]
    [InlineData("Ana", null)]
    [InlineData(" ", "García")]
    [InlineData("Ana", " ")]
    public void Create_IndividualWithoutNameParts_Throws(string? firstName, string? lastName)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            Customer.Create(
                CustomerCode.Create("CLI-00000001"),
                CustomerType.Individual,
                "Cliente Particular",
                TaxId.Create("12345678Z"),
                legalName: null,
                tradeName: null,
                firstName: firstName,
                lastName: lastName,
                fiscalAddress: CreateAddress("28001"),
                billingEmail: null,
                billingPhone: null,
                notes: null,
                utcNow: UtcNow));

        Assert.True(exception.ParamName is "FirstName" or "LastName");
    }

    [Theory]
    [InlineData("2801")]
    [InlineData("ABCDE")]
    [InlineData("280019")]
    public void Create_WithInvalidPostalCode_Throws(string postalCode)
    {
        var exception = Assert.Throws<ArgumentException>(() => CreateAddress(postalCode));

        Assert.Equal("postalCode", exception.ParamName);
    }

    [Theory]
    [InlineData("correo-invalido")]
    [InlineData("correo@")]
    [InlineData("@dominio.com")]
    public void Create_WithInvalidBillingEmail_Throws(string email)
    {
        var exception = Assert.Throws<ArgumentException>(() => EmailAddress.Create(email));

        Assert.Equal("value", exception.ParamName);
    }

    [Fact]
    public void AddContact_WithoutContactChannels_Throws()
    {
        var customer = CreateIndividual();

        var exception = Assert.Throws<ArgumentException>(() =>
            CustomerContact.Create(
                customer.Id,
                "María López",
                "Administración",
                email: null,
                phone: null,
                mobile: null,
                isPrimary: false,
                notes: null,
                orderNo: 0,
                utcNow: UtcNow));

        Assert.Equal("Email", exception.ParamName);
    }

    [Fact]
    public void AddFirstContact_AutomaticallySetsPrimary()
    {
        var customer = CreateIndividual();
        var contact = CustomerContact.Create(
            customer.Id,
            "María López",
            "Administración",
            email: EmailAddress.Create("maria@example.com"),
            phone: null,
            mobile: null,
            isPrimary: false,
            notes: null,
            orderNo: 0,
            utcNow: UtcNow);

        customer.AddContact(contact, UtcNow.AddMinutes(1));

        Assert.Single(customer.Contacts);
        Assert.True(customer.Contacts[0].IsPrimary);
    }

    [Fact]
    public void SetPrimaryContact_LeavesOnlyOnePrimaryContact()
    {
        var customer = CreateIndividual();
        var first = CustomerContact.Create(
            customer.Id,
            "María López",
            "Administración",
            email: EmailAddress.Create("maria@example.com"),
            phone: null,
            mobile: null,
            isPrimary: true,
            notes: null,
            orderNo: 0,
            utcNow: UtcNow);
        var second = CustomerContact.Create(
            customer.Id,
            "Pablo Díaz",
            "Compras",
            email: null,
            phone: PhoneNumber.Create("+34 911 000 111"),
            mobile: null,
            isPrimary: false,
            notes: null,
            orderNo: 1,
            utcNow: UtcNow);

        customer.AddContact(first, UtcNow.AddMinutes(1));
        customer.AddContact(second, UtcNow.AddMinutes(2));
        customer.SetPrimaryContact(second.Id, UtcNow.AddMinutes(3));

        Assert.Equal(2, customer.Contacts.Count);
        Assert.Single(customer.Contacts, contact => contact.IsPrimary);
        Assert.True(customer.Contacts.Single(contact => contact.Id == second.Id).IsPrimary);
        Assert.False(customer.Contacts.Single(contact => contact.Id == first.Id).IsPrimary);
    }

    private static readonly DateTime UtcNow = new(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);

    private static Customer CreateIndividual(string? displayName = "Cliente Particular")
    {
        return Customer.Create(
            CustomerCode.Create("CLI-00000001"),
            CustomerType.Individual,
            displayName,
            TaxId.Create("12345678Z"),
            legalName: null,
            tradeName: null,
            firstName: "Ana",
            lastName: "García",
            fiscalAddress: CreateAddress("28001"),
            billingEmail: null,
            billingPhone: null,
            notes: null,
            utcNow: UtcNow);
    }

    private static PostalAddress CreateAddress(string postalCode)
    {
        return PostalAddress.Create(
            line1: "Calle Mayor 10",
            line2: null,
            postalCode: postalCode,
            city: "Madrid",
            province: "Madrid",
            countryCode: "ES");
    }
}
