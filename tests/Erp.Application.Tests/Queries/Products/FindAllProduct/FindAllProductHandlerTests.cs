using Microsoft.Extensions.Logging;
using NSubstitute;
using System.Reflection;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Application.Queries.Products.FindAllProduct;
using Erp.Application.Tests.Factories;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Queries.Products.FindAllProduct;

public sealed class FindAllProductHandlerTests
{
    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();
    private readonly ILogger<FindAllProductHandler> _logger = Substitute.For<ILogger<FindAllProductHandler>>();
    private readonly IStorageService _storage = Substitute.For<IStorageService>();
    private readonly ICompanyRepository _companyRepository = Substitute.For<ICompanyRepository>();
    private readonly ICategoryRepository _categoryRepository = Substitute.For<ICategoryRepository>();
    private readonly IStockRepository _stockRepository = Substitute.For<IStockRepository>();
    private readonly FindAllProductHandler _handler;

    public FindAllProductHandlerTests()
    {
        _handler = new FindAllProductHandler(_repository, _logger, _storage, _companyRepository, _categoryRepository, _stockRepository);
    }

    private static FindAllProductQuery CriarQueryValida(
        int page = 1,
        int pageSize = 10)
        => new() { Page = page, PageSize = pageSize };

    private static PagedResult<Product> CriarPagedResultValido(
        IReadOnlyList<Product> items,
        int page = 1,
        int pageSize = 10,
        int? totalCount = null)
        => new(items, page, pageSize, totalCount ?? items.Count);

    [Fact]
    public async Task Handle_ComLoja_DeveTrazerOSaldoDaLojaEmUmaConsulta()
    {
        var company = Companies.CompanyTestData.Matriz(1);
        var product = ProductFactory.CriarProductValido();
        _companyRepository.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(company);
        _repository.ListAllAsync(1, 10, company, Arg.Any<CancellationToken>()).Returns(CriarPagedResultValido([product]));
        _stockRepository.QuantitiesAsync(1, Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<int, decimal> { [product.Id] = 7m });

        var result = await _handler.Handle(CriarQueryValida() with { CompanyId = 1 }, CancellationToken.None);

        Assert.Equal(7m, Assert.Single(result.Value!.Items).StockQuantity);
        await _stockRepository.Received(1).QuantitiesAsync(1, Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ComBuscaECategoria_DeveIncluirOsNiveisAbaixo()
    {
        _categoryRepository.ListAllAsync(Arg.Any<CancellationToken>()).Returns(Pricing.PricingTests.Arvore());
        _repository.SearchAsync(default, default, default, default, default, default, default, default)
            .ReturnsForAnyArgs(CriarPagedResultValido([ProductFactory.CriarProductValido()]));

        var result = await _handler.Handle(CriarQueryValida() with { Search = "cola", CategoryId = 2 }, CancellationToken.None);

        Assert.Single(result.Value!.Items);
        await _repository.Received(1).SearchAsync(1, 10, null, "cola",
            Arg.Is<IReadOnlyCollection<int>>(ids => ids.Order().SequenceEqual(new[] { 2, 3 })), null, false, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_SoBloqueados_DeveFiltrarETrazerOsBloqueiosNaResposta()
    {
        var product = ProductFactory.CriarProductValido();
        var block = ProductBlock.Create(1, ProductBlockType.Sale, 2, "Lote", 1).Value!;
        var blocks = (List<ProductBlock>)typeof(Product)
            .GetField("_blocks", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(product)!;
        blocks.Add(block);
        _repository.SearchAsync(default, default, default, default, default, default, default, default)
            .ReturnsForAnyArgs(CriarPagedResultValido([product]));

        var result = await _handler.Handle(CriarQueryValida() with { Blocked = ProductBlockType.Sale }, CancellationToken.None);

        Assert.Equal(new ProductBlockResponse(ProductBlockType.Sale, 2, "Lote"), Assert.Single(result.Value!.Items.Single().Blocks));
        await _repository.Received(1).SearchAsync(1, 10, null, null, null, ProductBlockType.Sale, false, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CategoriaInexistente_DeveRetornarNotFound()
    {
        _categoryRepository.ListAllAsync(Arg.Any<CancellationToken>()).Returns([]);

        var result = await _handler.Handle(CriarQueryValida() with { CategoryId = 9 }, CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task Handle_ComListaVazia_DeveRetornarPaginacaoVaziaERepassarParametros()
    {
        var query = CriarQueryValida(page: 2, pageSize: 5);

        var pagedResult = CriarPagedResultValido([], page: query.Page, pageSize: query.PageSize, totalCount: 0);

        _repository
            .ListAllAsync(query.Page, query.PageSize, Arg.Any<CancellationToken>())
            .Returns(pagedResult);

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var response = result.Value!;

        Assert.Empty(response.Items);
        Assert.Equal(query.Page, response.Page);
        Assert.Equal(query.PageSize, response.PageSize);
        Assert.Equal(0, response.TotalCount);

        await _repository
            .Received(1)
            .ListAllAsync(query.Page, query.PageSize, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ComProdutoSemImagemENemPreco_DeveMapearCamposSemChamarStorage()
    {
        var query = CriarQueryValida();
        var product = ProductFactory.CriarProductValido();

        var pagedResult = CriarPagedResultValido([product], page: query.Page, pageSize: query.PageSize);

        _repository
            .ListAllAsync(query.Page, query.PageSize, Arg.Any<CancellationToken>())
            .Returns(pagedResult);

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var response = result.Value!;

        Assert.Single(response.Items);

        var item = response.Items[0];
        Assert.Equal(product.Id, item.Id);
        Assert.Equal(product.Name, item.Name);
        Assert.Equal(product.Type, item.Type);
        Assert.Equal(product.Brand, item.Brand);
        Assert.Equal(product.Barcode, item.Barcode);
        Assert.Null(item.ImageUrl);
        Assert.Null(item.CurrentPrice);

        _storage.DidNotReceive().GetPublicUrl(Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_ComProdutoComImagem_DeveRetornarUrlPublicaDaImagem()
    {
        var query = CriarQueryValida();
        var product = ProductFactory.CriarProductValido();
        product.SetImage("product/arroz.jpg");

        var pagedResult = CriarPagedResultValido([product], page: query.Page, pageSize: query.PageSize);

        _repository
            .ListAllAsync(query.Page, query.PageSize, Arg.Any<CancellationToken>())
            .Returns(pagedResult);

        _storage
            .GetPublicUrl("product/arroz.jpg")
            .Returns("https://teste.com/product/arroz.jpg");

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var response = result.Value!;

        Assert.Equal("https://teste.com/product/arroz.jpg", response.Items[0].ImageUrl);

        _storage.Received(1).GetPublicUrl("product/arroz.jpg");
    }

    [Fact]
    public async Task Handle_ComVariosProdutos_DeveMapearTodosNaOrdemRecebida()
    {
        var query = CriarQueryValida();
        var produto1 = ProductFactory.CriarProductValido(name: "Arroz 1Kg");
        var produto2 = ProductFactory.CriarProductValido(name: "Feijão 1Kg");

        var pagedResult = CriarPagedResultValido(
            [produto1, produto2],
            page: query.Page,
            pageSize: query.PageSize,
            totalCount: 2);

        _repository
            .ListAllAsync(query.Page, query.PageSize, Arg.Any<CancellationToken>())
            .Returns(pagedResult);

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var response = result.Value!;

        Assert.Equal(2, response.Items.Count);
        Assert.Equal("Arroz 1Kg", response.Items[0].Name);
        Assert.Equal("Feijão 1Kg", response.Items[1].Name);
        Assert.Equal(2, response.TotalCount);
    }

    [Fact]
    public async Task Handle_SemCompanyId_DeveUsarPrecoDaRedeSemConsultarEmpresa()
    {
        var query = CriarQueryValida();
        var product = CompanyPriceData.CriarProductComPrecoDaFilialMaisRecente();

        _repository
            .ListAllAsync(query.Page, query.PageSize, Arg.Any<CancellationToken>())
            .Returns(CriarPagedResultValido([product]));

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(10.00m, result.Value!.Items[0].CurrentPrice!.Price);
        Assert.Null(result.Value!.Items[0].CurrentPrice!.CompanyId);
        Assert.Empty(_companyRepository.ReceivedCalls());
    }

    [Fact]
    public async Task Handle_ComPrecoDaFilialMaisRecente_DeveRetornarPrecoDaFilial()
    {
        var query = CriarQueryValida() with { CompanyId = CompanyPriceData.FilialId };
        var company = CompanyPriceData.CriarFilial();
        var product = CompanyPriceData.CriarProductComPrecoDaFilialMaisRecente();

        _companyRepository
            .FirstOrDefaultAsync(CompanyPriceData.FilialId, Arg.Any<CancellationToken>())
            .Returns(company);

        _repository
            .ListAllAsync(query.Page, query.PageSize, company, Arg.Any<CancellationToken>())
            .Returns(CriarPagedResultValido([product]));

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(9.00m, result.Value!.Items[0].CurrentPrice!.Price);
        Assert.Equal(CompanyPriceData.FilialId, result.Value!.Items[0].CurrentPrice!.CompanyId);
    }

    [Fact]
    public async Task Handle_ComPrecoDaMatriz_DeveHerdarNaFilial()
    {
        var query = CriarQueryValida() with { CompanyId = CompanyPriceData.FilialId };
        var company = CompanyPriceData.CriarFilial();
        var product = CompanyPriceData.CriarProductComPrecoDaMatriz();

        _companyRepository
            .FirstOrDefaultAsync(CompanyPriceData.FilialId, Arg.Any<CancellationToken>())
            .Returns(company);

        _repository
            .ListAllAsync(query.Page, query.PageSize, company, Arg.Any<CancellationToken>())
            .Returns(CriarPagedResultValido([product]));

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(11.00m, result.Value!.Items[0].CurrentPrice!.Price);
        Assert.Equal(CompanyPriceData.MatrizId, result.Value!.Items[0].CurrentPrice!.CompanyId);
    }

    [Fact]
    public async Task Handle_ComEmpresaInexistente_DeveFalhar()
    {
        var query = CriarQueryValida() with { CompanyId = CompanyPriceData.FilialId };

        _companyRepository
            .FirstOrDefaultAsync(CompanyPriceData.FilialId, Arg.Any<CancellationToken>())
            .Returns((Company?)null);

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Empresa não encontrada.", result.Error);
        Assert.Empty(_repository.ReceivedCalls());
    }

    [Fact]
    public async Task Handle_ComEmpresaDesabilitada_DeveFalhar()
    {
        var query = CriarQueryValida() with { CompanyId = CompanyPriceData.FilialId };

        _companyRepository
            .FirstOrDefaultAsync(CompanyPriceData.FilialId, Arg.Any<CancellationToken>())
            .Returns(CompanyPriceData.CriarFilialDesabilitada());

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("A empresa está inativa.", result.Error);
        Assert.Empty(_repository.ReceivedCalls());
    }
}