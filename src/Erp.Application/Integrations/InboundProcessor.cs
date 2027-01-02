using System.Globalization;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Orders;
using Erp.Application.Commands.Users;
using Erp.Application.Interfaces;
using Erp.Application.Queries.Pricing;
using Erp.Application.Rules;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.Interfaces;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Integrations;

/// <summary>
/// Leva a venda à situação que o pedido tem no canal. Tudo o que muda (venda, estoque e o próprio pedido) é gravado
/// em uma única transação, protegida pela versão do pedido e do saldo: se o serviço parar no meio, nada fica pela
/// metade, e dois processos no mesmo pedido geram uma venda só.
/// </summary>
public sealed class InboundProcessor
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    private readonly IInboundOrderRepository _inbounds;
    private readonly ISalesChannelRepository _channels;
    private readonly ICompanyRepository _companies;
    private readonly IUserRepository _users;
    private readonly IProductRepository _products;
    private readonly IProductBlockRepository _blocks;
    private readonly IStockRepository _stocks;
    private readonly IOrderRepository _orders;
    private readonly IStockLedger _ledger;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<InboundProcessor> _logger;

    public InboundProcessor(IInboundOrderRepository inbounds, ISalesChannelRepository channels, ICompanyRepository companies,
        IUserRepository users, IProductRepository products, IProductBlockRepository blocks, IStockRepository stocks,
        IOrderRepository orders, IStockLedger ledger, IUnitOfWork unitOfWork, ILogger<InboundProcessor> logger)
    {
        _inbounds = inbounds;
        _channels = channels;
        _companies = companies;
        _users = users;
        _products = products;
        _blocks = blocks;
        _stocks = stocks;
        _orders = orders;
        _ledger = ledger;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <summary>
    /// Falha só quando vale tentar de novo, como um saldo alterado no mesmo instante. Erro de cadastro fica
    /// gravado no pedido, e o resultado é sucesso.
    /// </summary>
    public async Task<Result> ProcessAsync(int inboundOrderId, CancellationToken ct)
    {
        var inbound = await _inbounds.FindForUpdateAsync(inboundOrderId, ct);

        if (inbound is null || inbound.Status != InboundOrderStatus.Received)
            return Result.Ok();

        var channel = await _channels.FindForUpdateAsync(inbound.ChannelId, ct);

        if (channel is null)
            return Result.Ok();

        var saleId = await _inbounds.FindSaleIdAsync(inbound.Id, ct);
        var sale = saleId is int id ? await _orders.FindForUpdateAsync(id, ct) : null;

        if (sale is not null)
        {
            var settled = await SettleSaleAsync(inbound, channel, sale, ct);

            if (settled.IsFailure)
                return settled;
        }
        else
        {
            var now = DateTime.UtcNow;

            switch (inbound.State)
            {
                case ChannelOrderState.Canceled:
                    inbound.Finish(InboundOrderStatus.Canceled, InboundAttemptResult.Canceled, [], now,
                        "Cancelado no canal antes de virar venda.");
                    break;
                case ChannelOrderState.Refunded:
                    inbound.Finish(InboundOrderStatus.Canceled, InboundAttemptResult.Canceled,
                        [Review(IntegrationErrorCode.RefundedInChannel, "O pedido foi reembolsado no canal antes de virar venda.")],
                        now, needsReview: true);
                    break;
                case ChannelOrderState.AwaitingPayment:
                    inbound.Finish(InboundOrderStatus.AwaitingPayment, InboundAttemptResult.Waiting, [], now,
                        "Esperando o pagamento no canal.");
                    break;
                default:
                    var sold = await SellAsync(inbound, channel, ct);

                    if (sold.IsFailure)
                        return sold;

                    break;
            }
        }

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsSuccess)
            _logger.LogInformation("Pedido recebido {InboundOrderId} processado: {Status}", inbound.Id, inbound.Status);

        return saved;
    }

    /// <summary>A venda já existe: só cancela, ou avisa que alguém precisa conferir. Nunca cria outra.</summary>
    private async Task<Result> SettleSaleAsync(InboundOrder inbound, SalesChannel channel, Order sale, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var canceled = sale.Status == OrderStatus.Canceled;

        if (inbound.State == ChannelOrderState.Canceled)
        {
            if (canceled)
            {
                inbound.Finish(InboundOrderStatus.Canceled, InboundAttemptResult.Canceled, [], now,
                    "Cancelado no canal; a venda já estava cancelada.");
                return Result.Ok();
            }

            var reason = $"Cancelado no canal {channel.Name}.";

            if (sale.Cancel(reason).IsFailure)
            {
                inbound.Finish(InboundOrderStatus.Completed, InboundAttemptResult.Failed,
                    [Review(IntegrationErrorCode.CanceledWithReturns,
                        $"O canal cancelou o pedido, mas a venda {sale.Id} tem devolução e não foi cancelada.")],
                    now, needsReview: true);
                return Result.Ok();
            }

            var returned = await _ledger.ReturnStockAsync(sale, channel.UserId, reason, ct);

            if (returned.IsFailure)
                return returned;

            inbound.Finish(InboundOrderStatus.Canceled, InboundAttemptResult.Canceled, [], now,
                $"Venda {sale.Id} cancelada e itens devolvidos ao estoque.");
            return Result.Ok();
        }

        if (inbound.State == ChannelOrderState.Refunded)
        {
            inbound.Finish(canceled ? InboundOrderStatus.Canceled : InboundOrderStatus.Completed, InboundAttemptResult.Waiting,
                [Review(IntegrationErrorCode.RefundedInChannel, $"O pedido foi reembolsado no canal. Confira a venda {sale.Id}.")],
                now, needsReview: !canceled);
            return Result.Ok();
        }

        if (canceled)
        {
            var paid = inbound.State == ChannelOrderState.Paid;
            inbound.Finish(InboundOrderStatus.Canceled, InboundAttemptResult.Canceled,
                paid
                    ? [Review(IntegrationErrorCode.ReactivatedAfterCancel,
                        $"O pedido está pago no canal, mas a venda {sale.Id} foi cancelada.")]
                    : [],
                now, needsReview: paid);
            return Result.Ok();
        }

        var issues = new List<InboundOrderIssue>();

        if (inbound.ContentHash != inbound.SoldContentHash || inbound.State == ChannelOrderState.AwaitingPayment)
            issues.Add(Review(IntegrationErrorCode.ChangedAfterSale,
                $"O pedido mudou no canal depois de virar a venda {sale.Id}. A venda não foi alterada."));

        if (inbound.ChannelWarning is not null)
            issues.Add(Review(IntegrationErrorCode.RefundedInChannel, inbound.ChannelWarning));

        inbound.Finish(InboundOrderStatus.Completed, InboundAttemptResult.Sold, issues, now,
            issues.Count == 0 ? $"Continua como a venda {sale.Id}." : null, issues.Count > 0);
        return Result.Ok();
    }

    private static InboundOrderIssue Review(IntegrationErrorCode code, string message) => new(code, message, isWarning: true);

    /// <summary>Confere tudo de uma vez e, sem nenhum erro, monta a venda com as mesmas regras do PDV.</summary>
    private async Task<Result> SellAsync(InboundOrder inbound, SalesChannel channel, CancellationToken ct)
    {
        var issues = new List<InboundOrderIssue>();
        var approval = new List<InboundOrderIssue>();

        void Error(IntegrationErrorCode code, string message, int? line = null, int? productId = null)
            => issues.Add(new InboundOrderIssue(code, message, line, productId));

        if (inbound.Problem is not null)
            Error(IntegrationErrorCode.PayloadInvalid, inbound.Problem);

        if (channel.IsDisabled)
            Error(IntegrationErrorCode.ChannelDisabled, $"O canal {channel.Name} está desligado.");

        var company = await _companies.FindActiveCompanyAsync(channel.CompanyId, ct);

        if (company.IsFailure)
            Error(IntegrationErrorCode.StoreUnavailable, "A loja do canal está inativa ou não existe mais.");

        var user = await _users.ValidateActiveUserAsync(channel.UserId, ct);

        if (user.IsFailure)
            Error(IntegrationErrorCode.UserUnavailable, "O responsável pelo canal está inativo ou não existe mais.");

        if (!string.Equals(inbound.Currency, "BRL", StringComparison.OrdinalIgnoreCase))
            Error(IntegrationErrorCode.CurrencyNotSupported, $"O pedido está em {inbound.Currency}, e não em reais.");

        var method = channel.PaymentMethodFor(inbound.PaymentCode);

        if (method is null)
            Error(IntegrationErrorCode.PaymentNotMapped, string.IsNullOrWhiteSpace(inbound.PaymentCode)
                ? "O pedido não diz como foi pago."
                : $"A forma de pagamento '{inbound.PaymentCode}' do canal não está configurada.");

        var items = inbound.Items.OrderBy(i => i.Line).ToList();

        if (items.Count == 0 && inbound.Problem is null)
            Error(IntegrationErrorCode.NoItems, "O pedido veio sem produtos.");

        var found = new Dictionary<int, Product>();
        var lines = new List<(InboundOrderItem Item, Product Product, ProductPackaging? Packaging)>();

        if (company.IsSuccess && items.Count > 0)
        {
            var ids = items.Where(i => i.RequestedProductId is > 0).Select(i => i.RequestedProductId!.Value).Distinct().ToList();
            var barcodes = items.SelectMany(i => new[] { i.Barcode, i.Sku }).OfType<string>().Distinct().ToList();
            var products = await _products.ListForSaleAsync(ids, barcodes, company.Value!, ct);

            foreach (var item in items)
            {
                var label = item.Name ?? item.Sku ?? item.Barcode ?? item.ExternalCode ?? $"item {item.Line}";
                var (product, packaging) = Find(products, item);

                item.Match(product?.Id);

                if (product is null)
                {
                    var codes = string.Join(", ", new[] { item.Barcode, item.Sku }.OfType<string>().Distinct());
                    Error(IntegrationErrorCode.ProductNotFound, codes.Length == 0
                        ? $"'{label}' veio sem código de barras nem SKU."
                        : $"'{label}' não foi encontrado pelo código {codes}.", item.Line);
                    continue;
                }

                found[product.Id] = product;
                lines.Add((item, product, packaging));

                var described = packaging is null ? product.Name : $"{product.Name} ({packaging.Name})";
                var unit = product.GetCurrentPriceForCompany(company.Value!)?.Price;
                // Numa embalagem, a quantidade e o preço do canal são dela.
                var price = packaging is null
                    ? unit
                    : packaging.PriceFor(unit, company.Value!.Id, company.Value.ParentCompanyId);
                var values = OrderItem.ValidateValues(item.Quantity, item.Discount);
                var quantity = values.IsSuccess ? product.ValidateQuantity(item.Quantity) : values;

                if (quantity.IsFailure)
                    Error(item.Quantity <= 0 || decimal.Round(item.Quantity, 3) != item.Quantity || values.IsSuccess
                        ? IntegrationErrorCode.InvalidQuantity
                        : IntegrationErrorCode.InvalidValue, $"{product.Name}: {quantity.Error}", item.Line, product.Id);

                if (item.UnitPrice <= 0 || decimal.Round(item.UnitPrice, 2) != item.UnitPrice
                    || item.Discount > Gross(item.Quantity, item.UnitPrice))
                {
                    Error(IntegrationErrorCode.InvalidValue, $"{product.Name}: preço ou desconto inválido.", item.Line, product.Id);
                    continue;
                }

                if (price is null)
                {
                    Error(IntegrationErrorCode.ProductWithoutPrice, $"{described} não tem preço de venda nesta loja.",
                        item.Line, product.Id);
                    continue;
                }

                if (channel.Type == ChannelType.SalesForce)
                {
                    // Vale o que o cliente vai pagar pela linha: desconto também é preço diferente.
                    var asked = Gross(item.Quantity, item.UnitPrice) - item.Discount;
                    var current = Gross(item.Quantity, price.Value);

                    if (asked != current && !inbound.PriceApproved)
                        approval.Add(new InboundOrderIssue(IntegrationErrorCode.PriceMismatch,
                            $"{described}: o pedido cobra {Money(asked)} e o preço atual dá {Money(current)}.",
                            item.Line, product.Id));
                }
                else if (item.UnitPrice != price)
                {
                    issues.Add(new InboundOrderIssue(IntegrationErrorCode.PriceDifference,
                        $"{described}: cobrado {Money(item.UnitPrice)}, preço atual {Money(price.Value)}.",
                        item.Line, product.Id, isWarning: true));
                }
            }

            if (found.Count > 0)
            {
                var balances = await _stocks.QuantitiesAsync(company.Value!.Id, found.Keys, ct);

                foreach (var group in lines.GroupBy(l => l.Product.Id))
                {
                    var wanted = group.Sum(l => l.Packaging?.ToUnits(l.Item.Quantity) ?? l.Item.Quantity);
                    var available = balances.GetValueOrDefault(group.Key);
                    var multiple = group.First().Product.ValidateSaleMultiple(wanted);

                    if (multiple.IsFailure && wanted > 0)
                        Error(IntegrationErrorCode.QuantityNotMultiple, multiple.Error, group.First().Item.Line, group.Key);

                    if (wanted > available)
                        Error(IntegrationErrorCode.InsufficientStock,
                            $"{group.First().Product.Name}: o pedido quer {Number(wanted)} e a loja tem {Number(available)}.",
                            group.First().Item.Line, group.Key);
                }

                foreach (var block in await _blocks.FindBlockedAsync(ProductBlockType.Sale, company.Value.Id,
                             found.Keys.ToList(), ct))
                    Error(IntegrationErrorCode.SaleBlocked, ProductBlockRules.SaleBlockedMessage(block),
                        lines.First(l => l.Product.Id == block.ProductId).Item.Line, block.ProductId);
            }
        }

        if (items.Count > 0 && inbound.Problem is null)
        {
            var sum = items.Sum(i => Gross(i.Quantity, i.UnitPrice) - i.Discount) + inbound.Shipping + inbound.Fees;

            if (Math.Abs(sum - inbound.Total) > 0.01m)
                Error(IntegrationErrorCode.TotalMismatch,
                    $"Itens, frete e taxas somam {Money(sum)}, mas o pedido diz {Money(inbound.Total)}.");
        }

        var now = DateTime.UtcNow;

        if (issues.Any(i => !i.IsWarning))
        {
            inbound.Finish(InboundOrderStatus.Failed, InboundAttemptResult.Failed, [.. issues, .. approval], now);
            return Result.Ok();
        }

        if (approval.Count > 0)
        {
            inbound.Finish(InboundOrderStatus.AwaitingApproval, InboundAttemptResult.Waiting, [.. approval, .. issues], now);
            return Result.Ok();
        }

        var created = Order.CreateForChannel(channel.CompanyId, channel.UserId, channel.Id, inbound.Id);

        if (created.IsFailure)
            return created;

        var order = created.Value!;

        foreach (var group in lines.GroupBy(l => (l.Product.Id, PackagingId: l.Packaging?.Id)))
        {
            var (quantity, unitPrice, discount) = Merge(group.Select(l => l.Item).ToList());
            var packaging = group.First().Packaging;
            var added = order.AddItem(group.Key.Id, quantity, unitPrice, discount,
                packaging is null ? null : new SalePackage(packaging.Id, packaging.Name, packaging.Units));

            if (added.IsFailure)
                return Reject(inbound, IntegrationErrorCode.InvalidValue, added.Error, now);
        }

        var checkout = order.Checkout([new PaymentInput(method!.Value, order.Amount)]);

        if (checkout.IsFailure)
            return Reject(inbound, IntegrationErrorCode.InvalidValue, checkout.Error, now);

        _orders.Add(order);

        // A conferência acima já passou; falhar aqui é o saldo ter mudado no meio, e vale tentar de novo.
        var stock = await _ledger.SellStockAsync(order, ct);

        if (stock.IsFailure)
            return stock;

        if (inbound.ChannelWarning is not null)
            issues.Add(Review(IntegrationErrorCode.RefundedInChannel, inbound.ChannelWarning));

        inbound.MarkSold();
        inbound.Finish(InboundOrderStatus.Completed, InboundAttemptResult.Sold, issues, now, "Virou venda.",
            inbound.ChannelWarning is not null);
        return Result.Ok();
    }

    private static Result Reject(InboundOrder inbound, IntegrationErrorCode code, string message, DateTime now)
    {
        inbound.Finish(InboundOrderStatus.Failed, InboundAttemptResult.Failed, [new InboundOrderIssue(code, message)], now);
        return Result.Ok();
    }

    /// <summary>
    /// O produto pelo Id e, sem ele, pelo código de barras e depois pelo SKU, que podem ser do produto (venda avulsa)
    /// ou de uma embalagem dele.
    /// </summary>
    private static (Product? Product, ProductPackaging? Packaging) Find(IReadOnlyCollection<Product> products,
        InboundOrderItem item)
    {
        string?[] codes = [item.Barcode, item.Sku];
        var byId = products.FirstOrDefault(p => p.Id == item.RequestedProductId);

        if (byId is not null)
        {
            var own = codes.Any(c => c is not null && c == byId.Barcode);
            return (byId, own ? null : codes.Select(byId.PackagingByBarcode).FirstOrDefault(k => k is not null));
        }

        foreach (var code in codes.OfType<string>())
        {
            if (products.FirstOrDefault(p => p.Barcode == code) is { } product)
                return (product, null);

            foreach (var candidate in products)
            {
                if (candidate.PackagingByBarcode(code) is { } packaging)
                    return (candidate, packaging);
            }
        }

        return (null, null);
    }

    /// <summary>
    /// A venda tem uma linha por produto e embalagem. Linhas do mesmo produto com preços diferentes viram uma com o preço
    /// médio arredondado para cima e o que sobrar no desconto, para o total da linha não mudar nem um centavo.
    /// </summary>
    public static (decimal Quantity, decimal UnitPrice, decimal Discount) Merge(IReadOnlyCollection<InboundOrderItem> items)
    {
        var quantity = items.Sum(i => i.Quantity);
        var gross = items.Sum(i => Gross(i.Quantity, i.UnitPrice));
        var discount = items.Sum(i => i.Discount);

        if (items.All(i => i.UnitPrice == items.First().UnitPrice) && Gross(quantity, items.First().UnitPrice) == gross)
            return (quantity, items.First().UnitPrice, discount);

        var unitPrice = Math.Ceiling(gross / quantity * 100) / 100;

        return (quantity, unitPrice, discount + Gross(quantity, unitPrice) - gross);
    }

    private static decimal Gross(decimal quantity, decimal unitPrice)
        => decimal.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero);

    private static string Money(decimal value) => value.ToString("C2", Brazil).Replace('\u00a0', ' ');
    private static string Number(decimal value) => value.ToString("0.###", Brazil);
}
