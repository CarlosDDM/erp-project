using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.ValueObjects;

namespace Erp.Domain.Entities;

public sealed class Order
{
    /// <summary>Teto do total, dentro do que a coluna numeric(18,2) comporta.</summary>
    public const decimal MaxAmount = 999_999_999_999.99m;

    public const int CancelReasonMaxLength = 500;

    public int Id { get; private set; }
    public int CompanyId { get; private set; }
    public int UserId { get; private set; }
    public decimal Amount { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public DateTime? CanceledAt { get; private set; }
    public string? CancelReason { get; private set; }

    /// <summary>Caixa em que a venda foi finalizada; nulo em pedidos pendentes e em vendas antigas.</summary>
    public int? CashSessionId { get; private set; }

    /// <summary>Preenchido ao vender: um caixa aberto na mesma gravação ainda não tem número.</summary>
    public CashSession? CashSession { get; private set; }

    /// <summary>Canal de fora do PDV por onde a venda entrou; nulo é venda do PDV.</summary>
    public int? ChannelId { get; private set; }

    /// <summary>Pedido recebido do canal que gerou esta venda. O banco só aceita uma venda para cada um.</summary>
    public int? InboundOrderId { get; private set; }

    private readonly List<OrderItem> _orderItems = [];
    private readonly List<OrderPayment> _orderPayments = [];
    private readonly List<Devolution> _devolutions = [];

    public IReadOnlyCollection<OrderItem> OrderItems => _orderItems.AsReadOnly();
    public IReadOnlyCollection<OrderPayment> OrderPayments => _orderPayments.AsReadOnly();
    public IReadOnlyCollection<Devolution> Devolutions => _devolutions.AsReadOnly();

    private Order() { }

    private Order(int companyId, int userId)
    {
        this.CompanyId = companyId;
        this.UserId = userId;
        this.Status = OrderStatus.Pending;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<Order> Create(int companyId, int userId)
    {
        if (companyId <= 0)
            return Result<Order>.Fail("O Id da empresa não pode ser zerado ou negativo.");

        if (userId <= 0)
            return Result<Order>.Fail("Informe um operador válido.");

        return Result<Order>.Ok(new Order(companyId, userId));
    }

    /// <summary>Venda de um canal: não passa por caixa nem entra na conferência de nenhum.</summary>
    public static Result<Order> CreateForChannel(int companyId, int userId, int channelId, int inboundOrderId)
    {
        if (channelId <= 0 || inboundOrderId <= 0)
            return Result<Order>.Fail("Informe o canal e o pedido recebido.");

        var created = Create(companyId, userId);

        if (created.IsSuccess)
        {
            created.Value!.ChannelId = channelId;
            created.Value.InboundOrderId = inboundOrderId;
        }

        return created;
    }

    /// <summary>
    /// Uma linha por produto e embalagem (a venda avulsa é uma linha à parte): se já está no pedido, soma a
    /// quantidade e o desconto e mantém o preço original. A quantidade é em embalagens, ou em unidades na avulsa.
    /// </summary>
    public Result AddItem(int productId, decimal quantity, decimal unitPrice, decimal discount, SalePackage? package = null)
    {
        var pending = EnsurePending();

        if (pending.IsFailure)
            return pending;

        // Valida o acréscimo antes da soma, para uma parcela inválida não se esconder no total da linha.
        var increment = OrderItem.ValidateValues(quantity, discount);

        if (increment.IsFailure)
            return increment;

        var units = package?.Units ?? 1;
        var item = FindItem(productId, package?.Id);

        // A embalagem mudou de tamanho com a venda aberta: somar misturaria caixas diferentes na mesma linha.
        if (item is not null && item.PackageUnits != units)
            return Result.Fail(
                $"A embalagem '{item.PackagingName}' mudou. Retire a linha dela da venda e leia de novo.",
                ErrorType.Conflict);

        var lineQuantity = (item?.Packages ?? 0) + quantity;
        var linePrice = item?.UnitPrice ?? unitPrice;
        var lineDiscount = (item?.Discount ?? 0) + discount;

        if (linePrice <= 0)
            return Result.Fail("O preço unitário deve ser maior que zero.");

        var line = ValidateLine(item, lineQuantity, units, linePrice, lineDiscount);

        if (line.IsFailure)
            return line;

        if (item is null)
        {
            var created = OrderItem.CreateLine(this.Id, productId, quantity, unitPrice, discount, package);

            if (created.IsFailure)
                return created;

            _orderItems.Add(created.Value!);
        }
        else
        {
            item.Change(lineQuantity, lineDiscount);
        }

        Recalculate();
        return Result.Ok();
    }

    public Result UpdateItem(int productId, decimal quantity, decimal discount, int? packagingId = null)
    {
        var pending = EnsurePending();

        if (pending.IsFailure)
            return pending;

        var item = FindItem(productId, packagingId);

        if (item is null)
            return ItemNotFound(productId);

        var values = OrderItem.ValidateValues(quantity, discount);

        if (values.IsFailure)
            return values;

        var line = ValidateLine(item, quantity, item.PackageUnits, item.UnitPrice, discount);

        if (line.IsFailure)
            return line;

        item.Change(quantity, discount);
        Recalculate();
        return Result.Ok();
    }

    public Result RemoveItem(int productId, int? packagingId = null)
    {
        var pending = EnsurePending();

        if (pending.IsFailure)
            return pending;

        var item = FindItem(productId, packagingId);

        if (item is null)
            return ItemNotFound(productId);

        _orderItems.Remove(item);
        Recalculate();
        return Result.Ok();
    }

    /// <summary>
    /// Recebe os valores entregues pelo cliente e grava o líquido aplicado à venda,
    /// de modo que os pagamentos sempre somem o total. O troco sai apenas do dinheiro.
    /// </summary>
    public Result Checkout(IReadOnlyCollection<PaymentInput> payments)
    {
        var pending = EnsurePending();

        if (pending.IsFailure)
            return pending;

        if (_orderItems.Count == 0)
            return Result.Fail("O pedido deve ter pelo menos um item.");

        if (this.Amount <= 0)
            return Result.Fail("O total do pedido deve ser maior que zero.");

        if (payments is null || payments.Count == 0)
            return Result.Fail("Informe pelo menos um pagamento.");

        foreach (var payment in payments)
        {
            if (payment is null)
                return Result.Fail("Pagamento inválido.");

            if (!Enum.IsDefined(payment.Method))
                return Result.Fail($"Forma de pagamento inválida: {payment.Method}");

            if (payment.Amount <= 0)
                return Result.Fail("O valor do pagamento deve ser maior que zero.");

            if (payment.Amount > MaxAmount)
                return Result.Fail("O valor do pagamento está fora do limite permitido.");

            if (decimal.Round(payment.Amount, 2) != payment.Amount)
                return Result.Fail("O valor do pagamento deve ter no máximo 2 casas decimais.");
        }

        if (payments.Count(p => p.Method == OrderPaymentMethod.Cash) > 1)
            return Result.Fail("Informe apenas um pagamento em dinheiro.");

        var tendered = payments.Sum(p => p.Amount);

        if (tendered < this.Amount)
            return Result.Fail("Os pagamentos não cobrem o total do pedido.");

        var nonCash = payments.Where(p => p.Method != OrderPaymentMethod.Cash).Sum(p => p.Amount);

        if (nonCash > this.Amount)
            return Result.Fail("Pagamentos sem ser em dinheiro não podem ultrapassar o total do pedido.");

        if (nonCash == this.Amount && payments.Any(p => p.Method == OrderPaymentMethod.Cash))
            return Result.Fail("O pagamento em dinheiro é desnecessário: os demais já cobrem o total do pedido.");

        var change = tendered - this.Amount;

        foreach (var payment in payments)
        {
            var applied = payment.Method == OrderPaymentMethod.Cash ? payment.Amount - change : payment.Amount;
            _orderPayments.Add(new OrderPayment(this.Id, payment.Method, applied, payment.Amount));
        }

        this.Status = OrderStatus.Approved;
        this.PaidAt = DateTime.UtcNow;
        this.UpdatedAt = this.PaidAt;
        return Result.Ok();
    }

    /// <summary>A validação é feita pelo caixa (<see cref="CashSession.RegisterSale"/>).</summary>
    internal void AssignCashSession(CashSession session)
    {
        this.CashSession = session;
        this.CashSessionId = session.Id > 0 ? session.Id : null;
    }

    /// <summary>Guarda em cada item o custo médio do momento da venda, para o lucro não mudar com compras futuras.</summary>
    public void RegisterCosts(IEnumerable<Stock> stocks)
    {
        foreach (var stock in stocks.Where(s => s.CompanyId == this.CompanyId))
        {
            // O custo é por unidade: vale para a linha avulsa e para as de embalagem do mesmo produto.
            foreach (var item in _orderItems.Where(i => i.ProductId == stock.ProductId))
                item.RegisterCost(stock.Cost);
        }
    }

    /// <summary>Exige as devoluções e seus itens carregados.</summary>
    public Result Cancel(string reason)
    {
        if (this.Status is not (OrderStatus.Pending or OrderStatus.Approved))
            return Result.Fail("Apenas pedidos pendentes ou aprovados podem ser cancelados.", ErrorType.Conflict);

        if (string.IsNullOrWhiteSpace(reason))
            return Result.Fail("O motivo do cancelamento é obrigatório.");

        if (reason.Length > CancelReasonMaxLength)
            return Result.Fail($"O motivo deve ter no máximo {CancelReasonMaxLength} caracteres.");

        if (_devolutions.SelectMany(d => d.DevolutionItems).Any(i => i.Status != DevolutionItemStatus.Canceled))
            return Result.Fail("O pedido possui devoluções e não pode ser cancelado.", ErrorType.Conflict);

        this.Status = OrderStatus.Canceled;
        this.CanceledAt = DateTime.UtcNow;
        this.CancelReason = reason;
        this.UpdatedAt = this.CanceledAt;
        return Result.Ok();
    }

    /// <summary>
    /// Registra uma devolução pendente, sem efeito no estoque. A alteração de UpdatedAt faz o token de
    /// concorrência do pedido serializar devoluções e cancelamento simultâneos.
    /// Exige os itens, as devoluções e os itens destas carregados.
    /// </summary>
    public Result<Devolution> AddDevolution(int companyId, int userId, string? reason,
        IReadOnlyCollection<DevolutionLineInput> items)
    {
        if (this.Status != OrderStatus.Approved)
            return DevolutionFail("Apenas pedidos aprovados aceitam devolução.", ErrorType.Conflict);

        var created = Devolution.CreateForOrder(this.Id, companyId, userId, reason);

        if (created.IsFailure)
            return created;

        if (items is null || items.Count == 0)
            return DevolutionFail("A devolução deve ter pelo menos um item.");

        if (items.Any(i => i is null))
            return DevolutionFail("Item inválido.");

        if (items.Select(i => i.OrderItemId).Distinct().Count() != items.Count)
            return DevolutionFail("Informe cada item do pedido apenas uma vez.");

        var devolution = created.Value!;

        foreach (var input in items)
        {
            var line = _orderItems.FirstOrDefault(i => i.Id == input.OrderItemId);

            if (line is null)
                return DevolutionFail($"O item {input.OrderItemId} não pertence ao pedido.", ErrorType.NotFound);

            // Pendentes também contam: já reservam parte da linha.
            var returned = _devolutions
                .SelectMany(d => d.DevolutionItems)
                .Where(i => i.OrderItemId == line.Id && i.Status != DevolutionItemStatus.Canceled)
                .ToList();

            var alreadyReturned = returned.Sum(i => i.Quantity);
            var returnable = line.Quantity - alreadyReturned;

            if (input.Quantity > returnable)
                return DevolutionFail(
                    $"A quantidade do item {line.Id} ultrapassa o que ainda pode ser devolvido: {returnable:0.###}.",
                    ErrorType.Conflict);

            var item = DevolutionItem.CreateLine(0, line.Id, input.Quantity, input.ReturnToStock, 0);

            if (item.IsFailure)
                return DevolutionFail(item.Error, item.ErrorType);

            // Calculado sobre o acumulado, para que devolver a linha em partes some exatamente o total dela.
            var accumulated = decimal.Round(line.Total * (alreadyReturned + input.Quantity) / line.Quantity, 2,
                MidpointRounding.AwayFromZero);

            item.Value!.SetRefund(Math.Max(0, accumulated - returned.Sum(i => i.RefundAmount)));
            devolution.AddItem(item.Value!);
        }

        _devolutions.Add(devolution);
        this.UpdatedAt = DateTime.UtcNow;
        return Result<Devolution>.Ok(devolution);
    }

    private static Result<Devolution> DevolutionFail(string error, ErrorType type = ErrorType.Validation)
        => Result<Devolution>.Fail(error, type);

    private Result EnsurePending() => this.Status == OrderStatus.Pending
        ? Result.Ok()
        : Result.Fail("Apenas pedidos pendentes podem ser alterados.", ErrorType.Conflict);

    private OrderItem? FindItem(int productId, int? packagingId)
        => _orderItems.FirstOrDefault(i => i.ProductId == productId && i.PackagingId == packagingId);

    private static Result ItemNotFound(int productId)
        => Result.Fail($"O produto {productId} não está no pedido.", ErrorType.NotFound);

    /// <summary>A quantidade é a de embalagens; o preço é o de cada uma.</summary>
    private Result ValidateLine(OrderItem? current, decimal quantity, int packageUnits, decimal unitPrice, decimal discount)
    {
        if (packageUnits > 1 && decimal.Truncate(quantity) != quantity)
            return Result.Fail("A quantidade de embalagens deve ser inteira.");

        var line = OrderItem.ValidateLine(quantity, unitPrice, discount);

        if (line.IsFailure)
            return line;

        if (quantity * packageUnits > OrderItem.MaxQuantity)
            return Result.Fail("A quantidade está fora do limite permitido.");

        if (this.Amount - (current?.Total ?? 0) + OrderItem.CalculateTotal(quantity, unitPrice, discount) > MaxAmount)
            return Result.Fail("O total do pedido está fora do limite permitido.");

        return Result.Ok();
    }

    private void Recalculate()
    {
        this.Amount = _orderItems.Sum(i => i.Total);
        this.UpdatedAt = DateTime.UtcNow;
    }
}
