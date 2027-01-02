namespace Erp.Domain.Inputs;

public sealed record DevolutionLineInput(int OrderItemId, decimal Quantity, bool ReturnToStock = true);
