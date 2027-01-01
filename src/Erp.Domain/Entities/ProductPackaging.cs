using Erp.Domain.Common;

namespace Erp.Domain.Entities;

/// <summary>
/// Uma forma de vender o produto em conjunto, como "Caixa com 12". O estoque, o custo e os relatórios continuam
/// em unidades: a embalagem só converte.
/// </summary>
public sealed class ProductPackaging
{
    public const int NameMaxLength = 50;
    public const int MaxUnits = 100_000;

    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>Quantas unidades do produto vão em cada embalagem.</summary>
    public int Units { get; private set; }

    public string? Barcode { get; private set; }

    /// <summary>Embalagem já usada não é apagada: desativada, deixa de ser vendida e solta o código de barras.</summary>
    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private readonly List<PackagingPrice> _prices = [];
    public IReadOnlyCollection<PackagingPrice> Prices => _prices.AsReadOnly();

    private ProductPackaging() { }

    public static Result<ProductPackaging> Create(int productId, string name, int units, string? barcode = null)
    {
        if (productId <= 0)
            return Result<ProductPackaging>.Fail("Informe um produto válido.");

        var packaging = new ProductPackaging { ProductId = productId, CreatedAt = DateTime.UtcNow };
        var changed = packaging.Change(name, units, barcode);

        if (changed.IsFailure)
            return Result<ProductPackaging>.Fail(changed.Error, changed.ErrorType);

        packaging.UpdatedAt = null;
        return Result<ProductPackaging>.Ok(packaging);
    }

    /// <summary>Mudar as unidades não altera vendas já feitas: cada linha guarda as que tinha.</summary>
    public Result Change(string name, int units, string? barcode)
    {
        name = name?.Trim() ?? string.Empty;

        if (name.Length is 0 or > NameMaxLength)
            return Result.Fail($"O nome da embalagem deve ter entre 1 e {NameMaxLength} caracteres.");

        if (units < 2 || units > MaxUnits)
            return Result.Fail($"A embalagem deve ter de 2 a {MaxUnits} unidades.");

        if (barcode is not null && (barcode.Length < 8 || barcode.Length > 20))
            return Result.Fail("O código de barras deve ter entre 8 e 20 caracteres");

        this.Name = name;
        this.Units = units;
        this.Barcode = barcode;
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    public void SetActive(bool active)
    {
        this.IsActive = active;
        this.UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>Quantas unidades são esta quantidade de embalagens. Usada na venda e na entrada de mercadoria.</summary>
    public decimal ToUnits(decimal packages) => packages * this.Units;

    /// <summary>
    /// Preço próprio vigente para a loja: como no produto, vale o registro mais novo entre o da rede, o da loja e o
    /// da matriz. Nulo quando não há, ou quando o último disse para voltar a calcular pelas unidades.
    /// </summary>
    public PackagingPrice? CurrentOwnPrice(int? companyId = null, int? parentCompanyId = null)
        => _prices
            .Where(p => p.CompanyId is null
                || (companyId is not null && p.CompanyId == companyId)
                || (parentCompanyId is not null && p.CompanyId == parentCompanyId))
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .FirstOrDefault() is { Price: not null } price
                ? price
                : null;

    /// <summary>O preço próprio ou, sem ele, as unidades vezes o preço da unidade. Nulo sem nenhum dos dois.</summary>
    public decimal? PriceFor(decimal? unitPrice, int? companyId = null, int? parentCompanyId = null)
        => CurrentOwnPrice(companyId, parentCompanyId)?.Price ?? unitPrice * this.Units;

    public void AddPrice(PackagingPrice price) => _prices.Add(price);
}
