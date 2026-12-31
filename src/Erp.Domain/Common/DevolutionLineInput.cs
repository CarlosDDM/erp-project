namespace Erp.Domain.Common;

public sealed record DevolutionLineInput(int OrderItemId, decimal Quantity, bool ReturnToStock = true);
