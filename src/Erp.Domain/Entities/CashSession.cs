using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;

namespace Erp.Domain.Entities;

/// <summary>
/// Sessão de caixa de um operador. Toda operação exige a sessão aberta e altera UpdatedAt, para que o token de
/// concorrência faça uma venda simultânea ao fechamento falhar com conflito.
/// </summary>
public sealed class CashSession
{
    public const int ClosingNoteMaxLength = 500;

    public int Id { get; private set; }
    public int CompanyId { get; private set; }

    /// <summary>Operador do caixa.</summary>
    public int UserId { get; private set; }
    public decimal OpeningAmount { get; private set; }

    /// <summary>Falso no caixa aberto sozinho: ninguém contou a gaveta, então o dinheiro dela é desconhecido.</summary>
    public bool OpeningKnown { get; private set; }

    /// <summary>Se o fechamento confere valores contados. Fixado na abertura, para a opção não mudar o meio do dia.</summary>
    public bool CountsOnClose { get; private set; }
    public CashSessionStatus Status { get; private set; }
    public DateTime OpenedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }
    public int? ClosedByUserId { get; private set; }
    public string? ClosingNote { get; private set; }

    private readonly List<CashMovement> _movements = [];
    private readonly List<CashClosing> _closings = [];

    public IReadOnlyCollection<CashMovement> Movements => _movements.AsReadOnly();
    public IReadOnlyCollection<CashClosing> Closings => _closings.AsReadOnly();

    private CashSession() { }

    private CashSession(int companyId, int userId, decimal openingAmount, bool openingKnown, bool countsOnClose)
    {
        this.CompanyId = companyId;
        this.UserId = userId;
        this.OpeningAmount = openingAmount;
        this.OpeningKnown = openingKnown;
        this.CountsOnClose = countsOnClose;
        this.Status = CashSessionStatus.Open;
        this.OpenedAt = DateTime.UtcNow;
    }

    /// <summary>Sabe-se quanto há na gaveta, então dá para recusar o que passa disso.</summary>
    private bool TracksDrawer => this.OpeningKnown && this.CountsOnClose;

    /// <summary>Caixa aberto sozinho, sem perguntar o dinheiro da gaveta.</summary>
    public static Result<CashSession> OpenAutomatically(int companyId, int userId, bool countsOnClose)
        => Create(companyId, userId, 0, false, countsOnClose);

    public static Result<CashSession> Open(int companyId, int userId, decimal openingAmount, bool countsOnClose = true)
        => Create(companyId, userId, openingAmount, true, countsOnClose);

    private static Result<CashSession> Create(int companyId, int userId, decimal openingAmount, bool openingKnown,
        bool countsOnClose)
    {
        if (companyId <= 0)
            return Result<CashSession>.Fail("O Id da empresa não pode ser zerado ou negativo.");

        if (userId <= 0)
            return Result<CashSession>.Fail("O Id do usuário não pode ser zerado ou negativo.");

        if (openingAmount < 0)
            return Result<CashSession>.Fail("O valor de abertura não pode ser negativo.");

        var amount = ValidateAmount(openingAmount);

        if (amount.IsFailure)
            return Result<CashSession>.Fail(amount.Error, amount.ErrorType);

        return Result<CashSession>.Ok(new CashSession(companyId, userId, openingAmount, openingKnown, countsOnClose));
    }

    /// <summary>
    /// Único cálculo do valor esperado por forma de pagamento. As vendas vêm do banco (pagamentos líquidos das vendas
    /// finalizadas na sessão, mesmo que canceladas depois) e as movimentações vêm da própria sessão, inclusive as
    /// ainda não gravadas. Exige as movimentações carregadas.
    /// </summary>
    public IReadOnlyDictionary<OrderPaymentMethod, decimal> CalculateExpected(
        IReadOnlyDictionary<OrderPaymentMethod, decimal> sales)
    {
        var expected = Enum.GetValues<OrderPaymentMethod>().ToDictionary(m => m, m => sales.GetValueOrDefault(m));

        expected[OrderPaymentMethod.Cash] += this.OpeningAmount;

        foreach (var movement in _movements)
        {
            expected[movement.PaymentMethod] += movement.Type == CashMovementType.Supply
                ? movement.Amount
                : -movement.Amount;
        }

        return expected;
    }

    /// <summary>Vincula a venda recém-finalizada a este caixa.</summary>
    public Result RegisterSale(Order order)
    {
        var open = EnsureOpen();

        if (open.IsFailure)
            return open;

        if (order.Status != OrderStatus.Approved || order.CashSessionId is not null || order.CashSession is not null)
            return Result.Fail("Apenas uma venda recém-finalizada pode ser registrada no caixa.", ErrorType.Conflict);

        if (order.ChannelId is not null)
            return Result.Fail("A venda de um canal não passa pelo caixa.", ErrorType.Conflict);

        if (order.CompanyId != this.CompanyId || order.UserId != this.UserId)
            return Result.Fail("O caixa deve ser do usuário e da empresa do pedido.", ErrorType.Conflict);

        order.AssignCashSession(this);
        Touch();
        return Result.Ok();
    }

    /// <summary>
    /// Recusa um lançamento feito sobre um caixa que já recebeu outro, como o repetido depois de uma demora.
    /// Dois ao mesmo tempo são barrados pelo token de concorrência. Exige as movimentações carregadas.
    /// </summary>
    public Result EnsureMovements(int? expected) => expected is null || expected == _movements.Count
        ? Result.Ok()
        : Result.Fail("O caixa recebeu outro lançamento. Confira antes de registrar de novo.", ErrorType.Conflict);

    public Result Supply(int userId, decimal amount, string reason)
    {
        var valid = ValidateManualMovement(userId, amount, reason);

        if (valid.IsFailure)
            return valid;

        AddMovement(new CashMovement(this.Id, userId, CashMovementType.Supply, OrderPaymentMethod.Cash, amount,
            reason: reason));
        return Result.Ok();
    }

    public Result Withdraw(int userId, decimal amount, string reason,
        IReadOnlyDictionary<OrderPaymentMethod, decimal> sales)
    {
        var valid = ValidateManualMovement(userId, amount, reason);

        if (valid.IsFailure)
            return valid;

        var available = EnsureCashAvailable(amount, sales);

        if (available.IsFailure)
            return available;

        AddMovement(new CashMovement(this.Id, userId, CashMovementType.Withdrawal, OrderPaymentMethod.Cash, amount,
            reason: reason));
        return Result.Ok();
    }

    /// <summary>Estorna, neste caixa, cada pagamento da venda cancelada. Exige os pagamentos do pedido.</summary>
    public Result RegisterSaleCancellation(int userId, Order order,
        IReadOnlyDictionary<OrderPaymentMethod, decimal> sales)
    {
        var allowed = EnsureOperator(userId, order.CompanyId);

        if (allowed.IsFailure)
            return allowed;

        var cash = order.OrderPayments
            .Where(p => p.PaymentMethod == OrderPaymentMethod.Cash)
            .Sum(p => p.Amount);

        if (cash > 0)
        {
            var available = EnsureCashAvailable(cash, sales);

            if (available.IsFailure)
                return available;
        }

        foreach (var payment in order.OrderPayments)
        {
            _movements.Add(new CashMovement(this.Id, userId, CashMovementType.SaleCancellation, payment.PaymentMethod,
                payment.Amount, orderId: order.Id, reason: order.CancelReason));
        }

        Touch();
        return Result.Ok();
    }

    /// <summary>Registra o reembolso de itens devolvidos na loja que recebe a mercadoria.</summary>
    public Result RegisterRefund(int userId, Devolution devolution, OrderPaymentMethod method, decimal amount,
        IReadOnlyDictionary<OrderPaymentMethod, decimal> sales)
    {
        var allowed = EnsureOperator(userId, devolution.CompanyId);

        if (allowed.IsFailure)
            return allowed;

        if (!Enum.IsDefined(method))
            return Result.Fail($"Forma de reembolso inválida: {method}");

        var valid = ValidatePositiveAmount(amount);

        if (valid.IsFailure)
            return valid;

        if (method == OrderPaymentMethod.Cash)
        {
            var available = EnsureCashAvailable(amount, sales);

            if (available.IsFailure)
                return available;
        }

        AddMovement(new CashMovement(this.Id, userId, CashMovementType.DevolutionRefund, method, amount,
            orderId: devolution.OrderId, devolutionId: devolution.Id, reason: devolution.Reason));
        return Result.Ok();
    }

    /// <summary>
    /// Com contagem, confere o contado com o esperado: a contagem é cega, a mensagem de erro cita só a forma de
    /// pagamento e diferenças não impedem o fechamento. Sem saber a abertura, o dinheiro é guardado como contado,
    /// sem comparação. Sem contagem, guarda o total recebido por forma de pagamento.
    /// </summary>
    public Result Close(int userId, IReadOnlyCollection<CashCountInput> counted, string? note,
        IReadOnlyDictionary<OrderPaymentMethod, decimal> sales)
    {
        var open = EnsureOpen();

        if (open.IsFailure)
            return open;

        if (userId <= 0)
            return Result.Fail("O Id do usuário não pode ser zerado ou negativo.");

        if (note is not null && note.Length > ClosingNoteMaxLength)
            return Result.Fail($"A observação deve ter no máximo {ClosingNoteMaxLength} caracteres.");

        var closed = this.CountsOnClose ? AddCounts(counted, sales) : AddTotals(sales);

        if (closed.IsFailure)
            return closed;

        this.Status = CashSessionStatus.Closed;
        this.ClosedByUserId = userId;
        this.ClosingNote = string.IsNullOrWhiteSpace(note) ? null : note;
        Touch();
        this.ClosedAt = this.UpdatedAt;
        return Result.Ok();
    }

    private Result AddCounts(IReadOnlyCollection<CashCountInput> counted,
        IReadOnlyDictionary<OrderPaymentMethod, decimal> sales)
    {
        if (counted is null || counted.Any(c => c is null))
            return Result.Fail("Informe os valores contados.");

        foreach (var count in counted)
        {
            if (!Enum.IsDefined(count.Method))
                return Result.Fail($"Forma de pagamento inválida: {count.Method}");

            if (count.Amount < 0)
                return Result.Fail("O valor contado não pode ser negativo.");

            var amount = ValidateAmount(count.Amount);

            if (amount.IsFailure)
                return amount;
        }

        if (counted.Select(c => c.Method).Distinct().Count() != counted.Count)
            return Result.Fail("Informe cada forma de pagamento apenas uma vez.");

        var expected = CalculateExpected(sales);
        var informed = counted.ToDictionary(c => c.Method, c => c.Amount);
        bool Comparable(OrderPaymentMethod method) => this.OpeningKnown || method != OrderPaymentMethod.Cash;
        var missing = expected
            .Where(e => e.Value != 0 && Comparable(e.Key) && !informed.ContainsKey(e.Key))
            .Select(e => e.Key)
            .ToList();

        if (missing.Count > 0)
            return Result.Fail($"Informe o valor contado para: {string.Join(", ", missing)}.");

        foreach (var (method, value) in expected)
        {
            var count = informed.GetValueOrDefault(method);

            if (this.OpeningKnown)
                _closings.Add(new CashClosing(this.Id, method, value, count));
            else if (method == OrderPaymentMethod.Cash)
            {
                if (informed.ContainsKey(method))
                    _closings.Add(new CashClosing(this.Id, method, null, count));
            }
            // Sem a abertura, uma forma sem venda não vira "conferido": não houve o que comparar.
            else if (value != 0 || count != 0)
                _closings.Add(new CashClosing(this.Id, method, value, count));
        }

        return Result.Ok();
    }

    /// <summary>O recebido por forma: vendas menos estornos e reembolsos. Suprimento e sangria não entram.</summary>
    private Result AddTotals(IReadOnlyDictionary<OrderPaymentMethod, decimal> sales)
    {
        foreach (var method in Enum.GetValues<OrderPaymentMethod>())
        {
            var total = sales.GetValueOrDefault(method) - _movements
                .Where(m => m.PaymentMethod == method
                    && m.Type is CashMovementType.SaleCancellation or CashMovementType.DevolutionRefund)
                .Sum(m => m.Amount);

            if (total != 0)
                _closings.Add(new CashClosing(this.Id, method, total, null));
        }

        return Result.Ok();
    }

    private void AddMovement(CashMovement movement)
    {
        _movements.Add(movement);
        Touch();
    }

    private void Touch() => this.UpdatedAt = DateTime.UtcNow;

    private Result EnsureOpen() => this.Status == CashSessionStatus.Open
        ? Result.Ok()
        : Result.Fail("O caixa já está fechado.", ErrorType.Conflict);

    private Result EnsureOperator(int userId, int companyId)
    {
        var open = EnsureOpen();

        if (open.IsFailure)
            return open;

        return userId == this.UserId && companyId == this.CompanyId
            ? Result.Ok()
            : Result.Fail("O caixa deve ser do usuário e da empresa da operação.", ErrorType.Conflict);
    }

    /// <summary>
    /// A mensagem não informa o saldo, para preservar a contagem cega. Sem saber quanto há na gaveta (abertura
    /// não informada ou caixa sem contagem), nada é recusado por falta de dinheiro.
    /// </summary>
    private Result EnsureCashAvailable(decimal amount, IReadOnlyDictionary<OrderPaymentMethod, decimal> sales)
        => !TracksDrawer || amount <= CalculateExpected(sales)[OrderPaymentMethod.Cash]
            ? Result.Ok()
            : Result.Fail("Não há dinheiro suficiente no caixa para esta operação.", ErrorType.Conflict);

    private Result ValidateManualMovement(int userId, decimal amount, string reason)
    {
        var open = EnsureOpen();

        if (open.IsFailure)
            return open;

        if (userId <= 0)
            return Result.Fail("O Id do usuário não pode ser zerado ou negativo.");

        var valid = ValidatePositiveAmount(amount);

        if (valid.IsFailure)
            return valid;

        if (string.IsNullOrWhiteSpace(reason))
            return Result.Fail("O motivo é obrigatório.");

        if (reason.Length > CashMovement.ReasonMaxLength)
            return Result.Fail($"O motivo deve ter no máximo {CashMovement.ReasonMaxLength} caracteres.");

        return Result.Ok();
    }

    private static Result ValidatePositiveAmount(decimal amount)
        => amount <= 0 ? Result.Fail("O valor deve ser maior que zero.") : ValidateAmount(amount);

    private static Result ValidateAmount(decimal amount)
    {
        if (amount > Order.MaxAmount)
            return Result.Fail("O valor está fora do limite permitido.");

        if (decimal.Round(amount, 2) != amount)
            return Result.Fail("O valor deve ter no máximo 2 casas decimais.");

        return Result.Ok();
    }
}
