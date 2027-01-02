using Erp.Domain.Common;

namespace Erp.Domain.ValueObjects;

public sealed record Address
{
    private static readonly HashSet<string> States =
    [
        "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG", "PA",
        "PB", "PR", "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO"
    ];

    public string Street { get; private set; } = string.Empty;
    public string Number { get; private set; } = string.Empty;
    public string? Complement { get; private set; }
    public string District { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string CityIbgeCode { get; private set; } = string.Empty;
    public string State { get; private set; } = string.Empty;
    public string ZipCode { get; private set; } = string.Empty;

    private Address() { }

    private Address(string street, string number, string? complement, string district, string city, string cityIbgeCode, string state, string zipCode)
    {
        this.Street = street;
        this.Number = number;
        this.Complement = complement;
        this.District = district;
        this.City = city;
        this.CityIbgeCode = cityIbgeCode;
        this.State = state;
        this.ZipCode = zipCode;
    }

    public static Result<Address> Create(string street, string number, string? complement, string district, string city, string cityIbgeCode, string state, string zipCode)
    {
        if (string.IsNullOrWhiteSpace(street) || street.Length > 150)
            return Result<Address>.Fail("O logradouro deve ter entre 1 e 150 caracteres.");

        if (string.IsNullOrWhiteSpace(number) || number.Length > 20)
            return Result<Address>.Fail("O número deve ter entre 1 e 20 caracteres.");

        if (complement is not null && (string.IsNullOrWhiteSpace(complement) || complement.Length > 100))
            return Result<Address>.Fail("O complemento deve ter entre 1 e 100 caracteres.");

        if (string.IsNullOrWhiteSpace(district) || district.Length > 100)
            return Result<Address>.Fail("O bairro deve ter entre 1 e 100 caracteres.");

        if (string.IsNullOrWhiteSpace(city) || city.Length > 100)
            return Result<Address>.Fail("A cidade deve ter entre 1 e 100 caracteres.");

        if (!HasExactDigits(cityIbgeCode, 7))
            return Result<Address>.Fail("O código IBGE da cidade deve ter 7 dígitos.");

        var normalizedState = state?.ToUpperInvariant();

        if (normalizedState is null || !States.Contains(normalizedState))
            return Result<Address>.Fail("UF inválida.");

        if (!HasExactDigits(zipCode, 8))
            return Result<Address>.Fail("O CEP deve ter 8 dígitos.");

        return Result<Address>.Ok(new Address(street, number, complement, district, city, cityIbgeCode, normalizedState, zipCode));
    }

    private static bool HasExactDigits(string value, int length)
        => value is not null && value.Length == length && value.All(char.IsAsciiDigit);
}
