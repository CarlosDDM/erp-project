using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

/// <summary>Conferência de uma forma de pagamento no fechamento do caixa.</summary>
public sealed class CashClosing
{
    public int Id { get; private set; }
    public int CashSessionId { get; private set; }
    public OrderPaymentMethod PaymentMethod { get; private set; }
    public decimal Expected { get; private set; }
    public decimal Counted { get; private set; }

    /// <summary>Positivo é sobra e negativo é falta; calculado, não é gravado.</summary>
    public decimal Difference => this.Counted - this.Expected;

    private CashClosing() { }

    internal CashClosing(int cashSessionId, OrderPaymentMethod method, decimal expected, decimal counted)
    {
        this.CashSessionId = cashSessionId;
        this.PaymentMethod = method;
        this.Expected = expected;
        this.Counted = counted;
    }
}
