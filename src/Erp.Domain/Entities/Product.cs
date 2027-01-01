using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

public sealed class Product
{
    public int Id { get; private set; }
    public string? Barcode { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Brand { get; private set; }
    public ProductType Type { get; private set; }
    public string? ImageUrl { get; private set; }

    /// <summary>Departamento, seção ou categoria; nulo enquanto não classificado.</summary>
    public int? CategoryId { get; private set; }

    /// <summary>Markup próprio, em %; nulo herda da classificação.</summary>
    public decimal? MarkupPercent { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public bool IsDeleted { get; private set; } = false;
    public DateTime? DeletedAt { get; private set; }


    private readonly List<SellingPrice> _sellingPrices = [];
    private readonly List<OrderItem> _orderItems = [];
    private readonly List<SupplierPurchasing> _suppliersPurchasing = [];
    private readonly List<Stock> _stocks = [];
    private readonly List<ProductBlock> _blocks = [];

    public IReadOnlyCollection<SellingPrice> SellingPrices => _sellingPrices.AsReadOnly();
    public IReadOnlyCollection<OrderItem> OrderItems => _orderItems.AsReadOnly();
    public IReadOnlyCollection<SupplierPurchasing> SuppliersPurchasing => _suppliersPurchasing.AsReadOnly();
    public IReadOnlyCollection<Stock> Stocks => _stocks.AsReadOnly();
    public IReadOnlyCollection<ProductBlock> Blocks => _blocks.AsReadOnly();

    public SellingPrice? CurrentPrice => _sellingPrices
        .Where(sp => sp.CompanyId is null)
        .OrderByDescending(sp => sp.CreatedAt)
        .ThenByDescending(sp => sp.Id)
        .FirstOrDefault();

    public SellingPrice? GetCurrentPriceForCompany(int companyId, int? parentCompanyId = null)
        => _sellingPrices
            .Where(sp => sp.CompanyId is null
                      || sp.CompanyId == companyId
                      || (parentCompanyId is not null && sp.CompanyId == parentCompanyId))
            .OrderByDescending(sp => sp.CreatedAt)
            .ThenByDescending(sp => sp.Id)
            .FirstOrDefault();

    public SellingPrice? GetCurrentPriceForCompany(Company company)
    {
        ArgumentNullException.ThrowIfNull(company);
        return GetCurrentPriceForCompany(company.Id, company.ParentCompanyId);
    }

    private Product() { }

    private Product(string name, ProductType type, string? brand = null, string? barcode = null)
    {
        this.Name = name;
        this.Type = type;
        this.Brand = brand;
        this.Barcode = barcode;
        this.CreatedAt = DateTime.UtcNow;
    }

    private Product UpdateProduct(string name, ProductType type, string? brand = null, string? barcode = null)
    {
        this.Name = name;
        this.Type = type;
        this.Brand = brand;
        this.Barcode = barcode;
        this.UpdatedAt = DateTime.UtcNow;
        return this;
    }

    public static Result<Product> Create(string name, ProductType type, string? brand = null, string? barcode = null)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            return Result<Product>.Fail("O nome deve ter entre 1 e 100 caracteres");

        if (!Enum.IsDefined<ProductType>(type))
            return Result<Product>.Fail($"Tipo de produto inválido: {type}");

        if (brand is not null && (string.IsNullOrWhiteSpace(brand) || brand.Length > 50))
            return Result<Product>.Fail("A marca deve ter entre 1 e 50 caracteres");

        if (barcode is not null && (barcode.Length < 8 || barcode.Length > 20))
            return Result<Product>.Fail("O código de barras deve ter entre 8 e 20 caracteres");

        return Result<Product>.Ok(new Product(name, type, brand, barcode));
    }

    public Result Update(string name, ProductType type, string? brand = null, string? barcode = null)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            return Result.Fail("O nome deve ter entre 1 e 100 caracteres");

        if (!Enum.IsDefined<ProductType>(type))
            return Result.Fail($"Tipo de produto inválido: {type}");

        if (brand is not null && (string.IsNullOrWhiteSpace(brand) || brand.Length > 50))
            return Result.Fail("A marca deve ter entre 1 e 50 caracteres");

        if (barcode is not null && (barcode.Length < 8 || barcode.Length > 20))
            return Result.Fail("O código de barras deve ter entre 8 e 20 caracteres");

        UpdateProduct(name, type, brand, barcode);
        return Result.Ok();
    }

    public Result MarkAsDeleted()
    {
        if (this.IsDeleted) 
            return Result.Fail("O produto já foi excluído.");

       this.IsDeleted = true;
       this.DeletedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    public Result SetImage(string imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
            return Result.Fail("O endereço da imagem é inválido.");

        this.ImageUrl = imagePath;
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    /// <summary>Marca que algo ligado ao produto mudou, para quem consulta só os alterados.</summary>
    public void Touch() => this.UpdatedAt = DateTime.UtcNow;

    public void SetCategory(Category? category)
    {
        this.CategoryId = category?.Id;
        this.UpdatedAt = DateTime.UtcNow;
    }

    public Result SetMarkup(decimal? markupPercent)
    {
        var valid = PriceMath.ValidateMarkup(markupPercent);

        if (valid.IsFailure)
            return valid;

        this.MarkupPercent = markupPercent;
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    /// <summary>Regra única de quantidade para estoque, compra, venda e devolução.</summary>
    public Result ValidateQuantity(decimal quantity)
    {
        if (this.Type == ProductType.Unit && decimal.Truncate(quantity) != quantity)
            return Result.Fail($"O produto '{this.Name}' é vendido por unidade e exige quantidade inteira.");

        return Result.Ok();
    }

    public Result AddSellingPrice(SellingPrice sellingPrice)
    {
        if (sellingPrice is null)
            return Result.Fail("Informe o preço de venda.");

        if (this.Id > 0 && sellingPrice.ProductId != this.Id)
            return Result.Fail("Este preço de venda é de outro produto.");

        _sellingPrices.Add(sellingPrice);
        return Result.Ok();
    }
}
