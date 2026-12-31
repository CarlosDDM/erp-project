using Erp.Domain.Entities;

namespace Erp.Application.Tests.Suppliers;

internal static class SupplierTestData
{
    public const string Cnpj = "11222333000181";
    public const string Telefone = "11988887777";
    public const string Email = "contato@fornecedor.com";

    public static Supplier Fornecedor(int id = 1)
    {
        var supplier = Supplier.Create("Fornecedor", Cnpj, Telefone, Email).Value!;
        typeof(Supplier).GetProperty(nameof(Supplier.Id))!.SetValue(supplier, id);
        return supplier;
    }
}
