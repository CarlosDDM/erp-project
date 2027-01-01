using Erp.Domain.Common;

namespace Erp.Domain.Entities;

/// <summary>Histórico do preço próprio de uma embalagem. Preço nulo: volta a valer unidades vezes a unidade.</summary>
public sealed class PackagingPrice
{
    public int Id { get; private set; }
    public int PackagingId { get; private set; }
    public int? CompanyId { get; private set; }
    public decimal? Price { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private PackagingPrice() { }

    public static Result<PackagingPrice> Create(int packagingId, decimal? price, int? companyId = null)
    {
        if (packagingId < 0)
            return Result<PackagingPrice>.Fail("Informe uma embalagem válida.");

        if (price is <= 0)
            return Result<PackagingPrice>.Fail("O preço não pode ser menor ou igual a 0.");

        if (price is decimal value && (decimal.Round(value, 2) != value || value > Order.MaxAmount))
            return Result<PackagingPrice>.Fail("O preço deve ter no máximo 2 casas decimais.");

        if (companyId is <= 0)
            return Result<PackagingPrice>.Fail("O Id da empresa não pode ser zerado ou negativo.");

        return Result<PackagingPrice>.Ok(new PackagingPrice
        {
            PackagingId = packagingId,
            Price = price,
            CompanyId = companyId,
            CreatedAt = DateTime.UtcNow
        });
    }
}
