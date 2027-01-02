using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Erp.Application.Commands.Products.SetProductMarkup;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Pricing.FindAllPricing;
using Erp.Application.Queries.Pricing.FindPricing;
using Erp.Application.Services;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.Pricing;

public sealed class PricingTests
{
    private readonly IPricingRepository _repository = Substitute.For<IPricingRepository>();
    private readonly ICompanyRepository _companies = Substitute.For<ICompanyRepository>();
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();

    internal static Category ComId(int id, string nome, Category? pai = null, decimal? markup = null)
    {
        var category = Category.Create(nome, pai, markup).Value!;
        typeof(Category).GetProperty(nameof(Category.Id), BindingFlags.Public | BindingFlags.Instance)!.SetValue(category, id);
        return category;
    }

    // 1 Mercearia (30%) > 2 Bebidas > 3 Refrigerantes (50%)
    internal static List<Category> Arvore()
    {
        var departamento = ComId(1, "Mercearia", null, 30);
        var secao = ComId(2, "Bebidas", departamento);
        return [departamento, secao, ComId(3, "Refrigerantes", secao, 50)];
    }

    private static ProductPricing Produto(int? categoryId = 3, decimal? markup = null, decimal? custo = 10, decimal? preco = 12)
        => new(7, "Cola", null, categoryId, markup, custo, custo, preco);

    [Theory]
    [InlineData(3, null, null, 50, "Category")]
    [InlineData(2, null, null, 30, "Department")]
    [InlineData(3, 20, null, 20, "Product")]
    [InlineData(3, 20, 80, 80, "Simulation")]
    public void From_DeveUsarOMarkupMaisEspecifico(int categoryId, int? proprio, int? simulado, int esperado, string origem)
    {
        var response = PricingResponse.From(Produto(categoryId, proprio), new CategoryIndex(Arvore()), simulado);

        Assert.Equal(esperado, response.TargetMarkupPercent);
        Assert.Equal(origem, response.TargetMarkupSource);
        Assert.Equal(10 + esperado / 10m, response.RecommendedPrice);
    }

    [Fact]
    public void From_SemCustoOuSemMarkup_NaoDeveRecomendar()
    {
        var index = new CategoryIndex(Arvore());

        var semCusto = PricingResponse.From(Produto(custo: null), index);
        Assert.Null(semCusto.RecommendedPrice);
        Assert.Null(semCusto.CurrentMarginPercent);
        Assert.Null(PricingResponse.From(Produto(categoryId: null), index).RecommendedPrice);
    }

    [Fact]
    public void CategoryIndex_DeveAcharNiveisEDescendentes()
    {
        var index = new CategoryIndex(Arvore());

        Assert.Equal("Mercearia", index.FindLevel(3, CategoryLevel.Department)!.Name);
        Assert.Null(index.FindLevel(2, CategoryLevel.Category));
        Assert.Equal([1, 2, 3], index.WithDescendants(1).Order());
    }

    [Fact]
    public async Task FindAll_AbaixoDoRecomendado_DeveFiltrarAntesDePaginar()
    {
        _companies.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(Company.Create("Matriz", CompanyType.Matriz).Value!);
        _categories.ListAllAsync(Arg.Any<CancellationToken>()).Returns(Arvore());
        _repository.ListAsync(default!, default, default, default, default).ReturnsForAnyArgs(
            [Produto(preco: 20), Produto(preco: 12), Produto(preco: null), Produto(custo: null)]);

        var result = await new FindAllPricingHandler(_repository, _companies, _categories)
            .Handle(new FindAllPricingQuery { CompanyId = 1, OnlyBelowRecommended = true, PageSize = 1 }, default);

        Assert.Equal(2, result.Value!.TotalCount);
        Assert.Equal(12, Assert.Single(result.Value.Items).CurrentPrice);
    }

    [Fact]
    public async Task FindAll_AbaixoDoRecomendado_DeveTrazerPrejuizoNaPrimeiraPagina()
    {
        _companies.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(Company.Create("Matriz", CompanyType.Matriz).Value!);
        _categories.ListAllAsync(Arg.Any<CancellationToken>()).Returns(Arvore());
        // Custo 10: vender a 12 só fica abaixo do recomendado; a 8 dá prejuízo.
        _repository.ListAsync(default!, default, default, default, default).ReturnsForAnyArgs(
            [Produto(preco: 12), Produto(preco: 8)]);

        var result = await new FindAllPricingHandler(_repository, _companies, _categories)
            .Handle(new FindAllPricingQuery { CompanyId = 1, OnlyBelowRecommended = true, PageSize = 1 }, default);

        Assert.Equal(8, Assert.Single(result.Value!.Items).CurrentPrice);
    }

    [Fact]
    public async Task Find_EmpresaInexistente_DeveRetornarNotFound()
    {
        var result = await new FindPricingHandler(_repository, _companies, _categories)
            .Handle(new FindPricingQuery(7, 9, null), default);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task SetMarkup_Invalido_NaoDeveGravar()
    {
        var products = Substitute.For<IProductRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        products.FindForUpdateAsync(7, Arg.Any<CancellationToken>()).Returns(Product.Create("Cola", ProductType.Unit).Value!);

        var result = await new SetProductMarkupHandler(products, unitOfWork, NullLogger<SetProductMarkupHandler>.Instance)
            .Handle(new SetProductMarkupCommand(7, -1), default);

        Assert.True(result.IsFailure);
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
