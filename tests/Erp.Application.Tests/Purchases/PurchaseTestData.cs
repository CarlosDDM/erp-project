using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.Purchases;

internal static class PurchaseTestData
{
    public static PurchaseDetail Detalhe(int id = 10, decimal quantity = 3m, decimal unitPrice = 2.50m) => new(
        id, 1, "Matriz", 1, "Fornecedor", 1, "Produto 1", 1, "Carlos", quantity, unitPrice, DateTime.UtcNow);
}
