using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Responses;

public sealed record AddressResponse(
    string Street,
    string Number,
    string? Complement,
    string District,
    string City,
    string CityIbgeCode,
    string State,
    string ZipCode
);

public sealed record CompanyResponse(
    int Id,
    string Name,
    CompanyType Type,
    string? Cnpj,
    int? ParentCompanyId,
    bool IsDisabled,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string? LegalName,
    string? StateRegistration,
    TaxRegime? TaxRegime,
    AddressResponse? Address
)
{
    public static CompanyResponse From(Company company) => new(
        company.Id,
        company.Name,
        company.Type,
        company.Cnpj,
        company.ParentCompanyId,
        company.IsDisabled,
        company.CreatedAt,
        company.UpdatedAt,
        company.LegalName,
        company.StateRegistration,
        company.TaxRegime,
        company.Address is null
            ? null
            : new AddressResponse(
                company.Address.Street,
                company.Address.Number,
                company.Address.Complement,
                company.Address.District,
                company.Address.City,
                company.Address.CityIbgeCode,
                company.Address.State,
                company.Address.ZipCode));
}
