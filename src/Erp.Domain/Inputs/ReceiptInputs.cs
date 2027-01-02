namespace Erp.Domain.Inputs;

/// <summary>O cabeçalho da nota. Frete, desconto e impostos são da nota inteira.</summary>
public sealed record ReceiptHeader(
    int SupplierId,
    string? Number,
    string? Series,
    DateOnly? IssuedOn,
    DateOnly? ArrivedOn,
    string? Note,
    decimal Freight = 0,
    decimal Discount = 0,
    decimal AddedTaxes = 0,
    decimal RecoverableTaxes = 0);

/// <summary>Um item como foi informado, já com os dados da embalagem.</summary>
public sealed record ReceiptItemInput(int ProductId, decimal Quantity, decimal UnitPrice, string? Note = null,
    int? PackagingId = null, string? PackagingName = null, int PackageUnits = 1);
