using Erp.Application.DTOs.Requests;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Application.Tests.Companies;

internal static class CompanyTestData
{
    public const string Cnpj = "11222333000181";

    public static Company Matriz(int id = 1) => ComId(Company.Create("Matriz", CompanyType.Matriz).Value!, id);

    public static Company Filial(int id = 2, int parentId = 1)
        => ComId(Company.Create("Filial", CompanyType.Filial, null, parentId).Value!, id);

    public static AddressRequest Endereco(string state = "SP")
        => new("Rua A", "10", null, "Centro", "São Paulo", "3550308", state, "01001000");

    private static Company ComId(Company company, int id)
    {
        typeof(Company).GetProperty(nameof(Company.Id))!.SetValue(company, id);
        return company;
    }
}
