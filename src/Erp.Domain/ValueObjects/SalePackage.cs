namespace Erp.Domain.ValueObjects;

/// <summary>A embalagem de uma linha de venda, como estava quando entrou nela.</summary>
public sealed record SalePackage(int Id, string Name, int Units);
