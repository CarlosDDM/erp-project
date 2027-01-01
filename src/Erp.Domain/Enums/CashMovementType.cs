using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

/// <summary>O valor da movimentação é sempre positivo; o tipo define o sinal.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CashMovementType
{
    Supply = 1,
    Withdrawal = 2,
    SaleCancellation = 3,
    DevolutionRefund = 4
}
