namespace Erp.Domain.ReadModels;

/// <summary>Um produto que não pode passar por uma operação em uma loja.</summary>
public sealed record BlockedProduct(int ProductId, string ProductName, string? Reason);
