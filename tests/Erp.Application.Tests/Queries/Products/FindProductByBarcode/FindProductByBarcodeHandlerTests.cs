using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Interfaces;
using Erp.Application.Queries.Products.FindProductByBarcode;
using Erp.Application.Tests.Factories;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Queries.Products.FindProductByBarcode;

public sealed class FindProductByBarcodeHandlerTests
{
    private readonly IStorageService _storage = Substitute.For<IStorageService>();
    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();
    private readonly ILogger<FindProductByBarcodeHandler> _logger = Substitute.For<ILogger<FindProductByBarcodeHandler>>();
    private readonly ICompanyRepository _companyRepository = Substitute.For<ICompanyRepository>();
    private readonly FindProductByBarcodeHandler _handler;

    private const string BarcodeValido = "7891234567890";

    public FindProductByBarcodeHandlerTests()
    {
        _handler = new FindProductByBarcodeHandler(_repository, _logger, _storage, _companyRepository);
    }

    private static FindProductByBarcodeQuery CriarQueryValida() => new(Barcode: BarcodeValido);

    [Fact]
    public async Task Handle_ComProdutoSemImagem_DeveRetornarProdutoSemChamarStorage()
    {
        var product = ProductFactory.CriarProductValido();
        var query = CriarQueryValida();

        _repository
            .FirstOrDefaultByBarcodeAsync(query.Barcode, Arg.Any<CancellationToken>())
            .Returns(product);

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);

        var response = result.Value!;
        Assert.Equal(product.Name, response.Name);
        Assert.Equal(product.Type, response.Type);
        Assert.Null(response.Barcode);
        Assert.Null(response.Brand);
        Assert.Null(response.CurrentPrice);
        Assert.Null(response.ImageUrl);

        await _repository
            .Received(1)
            .FirstOrDefaultByBarcodeAsync(query.Barcode, Arg.Any<CancellationToken>());

        _storage
            .DidNotReceive()
            .GetPublicUrl(Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_ComProdutoComImagem_DeveRetornarUrlPublicaDaImagem()
    {
        var product = ProductFactory.CriarProductValido();
        product.SetImage("product/arroz.jpg");

        var query = CriarQueryValida();

        _repository
            .FirstOrDefaultByBarcodeAsync(query.Barcode, Arg.Any<CancellationToken>())
            .Returns(product);

        _storage
            .GetPublicUrl(product.ImageUrl!)
            .Returns("https://teste.com/product/arroz.jpg");

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);

        var response = result.Value!;
        Assert.Equal(product.Name, response.Name);
        Assert.Equal(product.Type, response.Type);
        Assert.Equal("https://teste.com/product/arroz.jpg", response.ImageUrl);
        Assert.Null(response.Barcode);
        Assert.Null(response.Brand);
        Assert.Null(response.CurrentPrice);

        await _repository
            .Received(1)
            .FirstOrDefaultByBarcodeAsync(query.Barcode, Arg.Any<CancellationToken>());

        _storage
            .Received(1)
            .GetPublicUrl(product.ImageUrl!);
    }

    [Fact]
    public async Task Handle_ComProdutoNaoEncontrado_DeveFalharERetornarErro()
    {
        var query = CriarQueryValida();

        _repository
            .FirstOrDefaultByBarcodeAsync(query.Barcode, Arg.Any<CancellationToken>())
            .Returns((Product?)null);

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Produto não encontrado.", result.Error);

        await _repository
            .Received(1)
            .FirstOrDefaultByBarcodeAsync(query.Barcode, Arg.Any<CancellationToken>());

        _storage
            .DidNotReceive()
            .GetPublicUrl(Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_SemCompanyId_DeveUsarPrecoDaRedeSemConsultarEmpresa()
    {
        var query = CriarQueryValida();
        var product = CompanyPriceData.CriarProductComPrecoDaFilialMaisRecente();

        _repository
            .FirstOrDefaultByBarcodeAsync(query.Barcode, Arg.Any<CancellationToken>())
            .Returns(product);

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(10.00m, result.Value!.CurrentPrice!.Price);
        Assert.Null(result.Value!.CurrentPrice!.CompanyId);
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
            .FirstOrDefaultByBarcodeAsync(query.Barcode, company, Arg.Any<CancellationToken>())
            .Returns(product);

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(9.00m, result.Value!.CurrentPrice!.Price);
        Assert.Equal(CompanyPriceData.FilialId, result.Value!.CurrentPrice!.CompanyId);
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
            .FirstOrDefaultByBarcodeAsync(query.Barcode, company, Arg.Any<CancellationToken>())
            .Returns(product);

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(11.00m, result.Value!.CurrentPrice!.Price);
        Assert.Equal(CompanyPriceData.MatrizId, result.Value!.CurrentPrice!.CompanyId);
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