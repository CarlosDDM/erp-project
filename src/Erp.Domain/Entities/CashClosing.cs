using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

/// <summary>
/// Uma forma de pagamento no fechamento do caixa. Com contagem, o esperado e o contado; sem contagem, só o total
/// recebido (em Expected); com a abertura desconhecida, o dinheiro tem só o contado.
/// </summary>
public sealed class CashClosing
{
    public int Id { get; private set; }
    public int CashSessionId { get; private set; }
    public OrderPaymentMethod PaymentMethod { get; private set; }
    public decimal? Expected { get; private set; }
    public decimal? Counted { get; private set; }

    /// <summary>Positivo é sobra e negativo é falta; nulo sem os dois valores. Calculado, não é gravado.</summary>
    public decimal? Difference => this.Counted - this.Expected;

    private CashClosing() { }

    internal CashClosing(int cashSessionId, OrderPaymentMethod method, decimal? expected, decimal? counted)
    {
        this.CashSessionId = cashSessionId;
        this.PaymentMethod = method;
        this.Expected = expected;
        this.Counted = counted;
    }
}
