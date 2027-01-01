using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using ProductEntity = Erp.Domain.Entities.Product;

namespace Erp.Application.Commands.Orders;

internal static class OrderRules
{
    public static Result OrderNotFound(int id) => Result.Fail($"Pedido {id} não encontrado.", ErrorType.NotFound);

    public static Result ProductNotFound(int productId)
        => Result.Fail($"Produto {productId} não encontrado.", ErrorType.NotFound);

    public static async Task<Result<Company>> FindActiveCompanyAsync(
        this ICompanyRepository repository, int companyId, CancellationToken ct)
    {
        var company = await repository.FirstOrDefaultAsync(companyId, ct);

        if (company is null)
            return Result<Company>.Fail($"Empresa {companyId} não encontrada.", ErrorType.NotFound);

        if (company.IsDisabled)
            return Result<Company>.Fail($"A empresa {companyId} está desabilitada.");

        return Result<Company>.Ok(company);
    }

    /// <summary>
    /// Inclui os itens com o preço vigente para a empresa, buscando todos os produtos de uma vez.
    /// A quantidade é validada sobre o total de cada linha.
    /// </summary>
    public static async Task<Result> AddItemsAsync(this IProductRepository repository, Order order, Company company,
        IReadOnlyCollection<OrderItemRequest> items, IProductBlockRepository blocks, CancellationToken ct)
    {
        foreach (var item in items)
        {
            if (item is null)
                return Result.Fail("Item inválido.");

            if ((item.ProductId is null) == string.IsNullOrWhiteSpace(item.Barcode))
                return Result.Fail("Informe o Id do produto ou o código de barras, apenas um deles.");
        }

        var ids = items.Where(i => i.ProductId is not null).Select(i => i.ProductId!.Value).Distinct().ToList();
        var barcodes = items.Where(i => i.ProductId is null).Select(i => i.Barcode!).Distinct().ToList();

        var products = await repository.ListForSaleAsync(ids, barcodes, company, ct);
        var changed = new Dictionary<int, ProductEntity>();

        foreach (var item in items)
        {
            var product = item.ProductId is int id
                ? products.FirstOrDefault(p => p.Id == id)
                : products.FirstOrDefault(p => p.Barcode == item.Barcode);

            if (product is null)
                return item.ProductId is int missing
                    ? ProductNotFound(missing)
                    : Result.Fail($"Produto com código de barras '{item.Barcode}' não encontrado.", ErrorType.NotFound);

            var price = product.GetCurrentPriceForCompany(company);

            if (price is null)
                return Result.Fail($"O produto '{product.Name}' não possui preço de venda cadastrado.");

            var added = order.AddItem(product.Id, item.Quantity, price.Price, item.Discount);

            if (added.IsFailure)
                return added;

            changed[product.Id] = product;
        }

        var allowed = await blocks.ValidateSaleAllowedAsync(company.Id, changed.Keys, ct);

        if (allowed.IsFailure)
            return allowed;

        foreach (var line in order.OrderItems)
        {
            if (!changed.TryGetValue(line.ProductId, out var product))
                continue;

            var quantity = product.ValidateQuantity(line.Quantity);

            if (quantity.IsFailure)
                return quantity;
        }

        return Result.Ok();
    }

    /// <summary>Relê o pedido já gravado, com nomes de empresa, usuário e produtos.</summary>
    public static async Task<Result<OrderResponse>> ReadResponseAsync(
        this IOrderRepository repository, int orderId, CancellationToken ct)
    {
        var detail = await repository.FindDetailAsync(orderId, ct);

        return detail is null
            ? Result<OrderResponse>.Fail($"Pedido {orderId} não encontrado.", ErrorType.NotFound)
            : Result<OrderResponse>.Ok(OrderResponse.From(detail));
    }
}
