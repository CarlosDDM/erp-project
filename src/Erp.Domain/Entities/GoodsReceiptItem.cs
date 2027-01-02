using Erp.Domain.Common;

namespace Erp.Domain.Entities;

/// <summary>Uma linha da nota. Quantidade e preço são os da embalagem em que veio.</summary>
public sealed class GoodsReceiptItem
{
    public const int NoteMaxLength = 300;

    public int Id { get; private set; }
    public int ReceiptId { get; private set; }

    /// <summary>Ordem na nota.</summary>
    public int Position { get; private set; }

    public int ProductId { get; private set; }

    /// <summary>Nulo quando veio em unidades. O nome e as unidades ficam gravados para o histórico não mudar.</summary>
    public int? PackagingId { get; private set; }

    public string? PackagingName { get; private set; }
    public int PackageUnits { get; private set; } = 1;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public string? Note { get; private set; }

    /// <summary>Quantas unidades do produto a linha soma.</summary>
    public decimal Units => Quantity * PackageUnits;

    /// <summary>Valor da linha, sem frete, desconto nem impostos.</summary>
    public decimal Total => decimal.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero);

    private GoodsReceiptItem() { }

    internal GoodsReceiptItem(int position, ReceiptItemInput input)
    {
        Position = position;
        ProductId = input.ProductId;
        PackagingId = input.PackagingId;
        PackagingName = input.PackagingName;
        PackageUnits = input.PackageUnits;
        Quantity = input.Quantity;
        UnitPrice = input.UnitPrice;
        Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
    }
}
