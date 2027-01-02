using NSubstitute;
using Erp.Application.Services;
using Erp.Application.Tests.Blocks;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Application.Tests.Companies;
using Erp.Application.Tests.Users;
using Erp.Domain.ReadModels;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Tests.Stocks;

/// <summary>Imita o contexto: o que foi adicionado é reencontrado nas buscas seguintes.</summary>
internal sealed class FakeStockRepository : IStockRepository
{
    public List<Stock> Stocks { get; } = [];
    public List<Stock> Added { get; } = [];
    public List<StockMovement> Movements { get; } = [];
    public int Searches { get; private set; }

    public Stock Com(int companyId, int productId, decimal quantity)
    {
        var stock = Stock.Create(companyId, productId, quantity).Value!;
        Stocks.Add(stock);
        return stock;
    }

    public Task<List<Stock>> FindForUpdateAsync(IReadOnlyCollection<StockKey> keys, CancellationToken ct = default)
    {
        Searches++;
        return Task.FromResult(Stocks.Where(s => keys.Contains(new StockKey(s.CompanyId, s.ProductId))).ToList());
    }

    public void Add(Stock stock)
    {
        Stocks.Add(stock);
        Added.Add(stock);
    }

    public void Add(StockMovement movement) => Movements.Add(movement);

    public Task<string?> FindProductNameAsync(int productId, CancellationToken ct = default)
        => Task.FromResult<string?>($"Produto {productId}");

    public Task<PagedResult<StockBalance>> ListBalancesAsync(int pageNumber, int pageSize, int? companyId = null, int? productId = null,
        string? search = null, bool onlyAvailable = false, bool onlyOutOfStock = false, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<Dictionary<int, decimal>> QuantitiesAsync(int companyId, IReadOnlyCollection<int> productIds, CancellationToken ct = default)
        => Task.FromResult(Stocks.Where(s => s.CompanyId == companyId && productIds.Contains(s.ProductId))
            .ToDictionary(s => s.ProductId, s => s.Quantity));

    public Task<PagedResult<StockMovementDetail>> ListMovementsAsync(int pageNumber, int pageSize, int? companyId = null, int? productId = null,
        StockMovementType? type = null, DateTime? from = null, DateTime? to = null, CancellationToken ct = default)
        => throw new NotSupportedException();
}

/// <summary>Empresas 1 e 2, usuário 1 e produto 1 válidos; estoque em memória com o ledger real.</summary>
internal sealed class StockScenario
{
    public FakeStockRepository Stock { get; } = new();
    public StockLedger Ledger { get; }
    public FakeProductBlockRepository Blocks { get; } = new();
    public ICompanyRepository Companies { get; } = Substitute.For<ICompanyRepository>();
    public IProductRepository Products { get; } = Substitute.For<IProductRepository>();
    public IUserRepository Users { get; } = Substitute.For<IUserRepository>();
    public IUnitOfWork UnitOfWork { get; } = UserTestData.UnitOfWork();

    public StockScenario(ProductType type = ProductType.Unit)
    {
        Ledger = new StockLedger(Stock);
        ComEmpresa(CompanyTestData.Matriz(1));
        ComEmpresa(CompanyTestData.Filial(2));
        Users.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(UserTestData.Usuario());
        ComProdutos(Produto(1, type));
    }

    public void ComEmpresa(Company company)
        => Companies.FirstOrDefaultAsync(company.Id, Arg.Any<CancellationToken>()).Returns(company);

    public void ComProdutos(params Product[] products)
        => Products.ListByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(products.ToList());

    public void DesabilitarEmpresa(int id)
    {
        var company = CompanyTestData.Matriz(id);
        company.DisableCompany();
        ComEmpresa(company);
    }

    public void DesabilitarUsuario()
    {
        var user = UserTestData.Usuario();
        user.Disable();
        Users.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(user);
    }

    public static Product Produto(int id, ProductType type = ProductType.Unit)
    {
        var product = Product.Create($"Produto {id}", type).Value!;
        typeof(Product).GetProperty(nameof(Product.Id))!.SetValue(product, id);
        return product;
    }

    public Task NaoDeveSalvar() => UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
}
