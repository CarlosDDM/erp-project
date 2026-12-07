using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.SellingPrice.CreateSellingPrice;
using Erp.Application.Tests.Factories;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Commands.CreateSellingPrice;

public sealed class CreateSellingPriceHandlerTests
{
    private readonly IProductRepository _productRepository = Substitute.For<IProductRepository>();
    private readonly ISellingPriceRepository _sellingPriceRepository = Substitute.For<ISellingPriceRepository>();
    private readonly ICompanyRepository _companyRepository = Substitute.For<ICompanyRepository>();
    private readonly ILogger<CreateSellingPriceHandler> _logger = Substitute.For<ILogger<CreateSellingPriceHandler>>();
    private readonly CreateSellingPriceHandler _handler;

    private static readonly int ProductId = 1;

    public CreateSellingPriceHandlerTests()
    {
        _handler = new CreateSellingPriceHandler(_sellingPriceRepository, _productRepository, _companyRepository, _logger);
    }

    private static CreateSellingPriceCommand CriarCommand(int? productId = null, decimal? price = null, int? companyId = null) 
    => new(productId ?? ProductId, price ?? 25.5m, companyId);

    [Fact]
    public async Task Handle_ComDadosValidos_DeveRetornarSucessoEPersistirSellingPrice()
    {
        var product = ProductFactory.CriarProductValido();
        var command = CriarCommand();
        var sellingPrice = SellingPriceFactory.Criar(command.ProductId, command.Price);

        var start = DateTime.UtcNow;

        _productRepository
            .FirstOrDefaultAsync(command.ProductId, Arg.Any<CancellationToken>())
            .Returns(product);

        _sellingPriceRepository
            .AddAsync(Arg.Any<SellingPrice>(), Arg.Any<CancellationToken>())
            .Returns(x => x.Arg<SellingPrice>());

        var result = await _handler.Handle(command, CancellationToken.None);

        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var response = result.Value!;

        Assert.Equal(command.Price, response.Price);
        Assert.Null(response.CompanyId);
        Assert.InRange(response.CreatedAt, start, finish);

        await _productRepository
            .Received(1)
            .FirstOrDefaultAsync(command.ProductId, Arg.Any<CancellationToken>());

        await _companyRepository
            .DidNotReceive()
            .FirstOrDefaultAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());

        await _sellingPriceRepository
            .Received(1)
            .AddAsync(Arg.Is<SellingPrice>(x => x.ProductId == command.ProductId && x.Price == command.Price && x.CompanyId == null), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ComCompanyIdValido_DeveRetornarSucessoEPersistirSellingPriceComCompanyId()
    {
        var product = ProductFactory.CriarProductValido();
        var company = Company.Create("Filial Centro", CompanyType.Filial, parentCompanyId: 1).Value!;
        var command = CriarCommand(companyId: 2);

        _productRepository
            .FirstOrDefaultAsync(command.ProductId, Arg.Any<CancellationToken>())
            .Returns(product);

        _companyRepository
            .FirstOrDefaultAsync(2, Arg.Any<CancellationToken>())
            .Returns(company);

        _sellingPriceRepository
            .AddAsync(Arg.Any<SellingPrice>(), Arg.Any<CancellationToken>())
            .Returns(x => x.Arg<SellingPrice>());

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.CompanyId);
        Assert.Equal(command.Price, result.Value.Price);

        await _companyRepository
            .Received(1)
            .FirstOrDefaultAsync(2, Arg.Any<CancellationToken>());

        await _sellingPriceRepository
            .Received(1)
            .AddAsync(Arg.Is<SellingPrice>(x => x.ProductId == command.ProductId && x.Price == command.Price && x.CompanyId == 2), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ComCompanyNaoEncontrada_DeveRetornarError()
    {
        var product = ProductFactory.CriarProductValido();
        var command = CriarCommand(companyId: 99);

        _productRepository
            .FirstOrDefaultAsync(command.ProductId, Arg.Any<CancellationToken>())
            .Returns(product);

        _companyRepository
            .FirstOrDefaultAsync(99, Arg.Any<CancellationToken>())
            .Returns((Company?)null);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("A Company não existe ou não encontrada.", result.Error);

        await _sellingPriceRepository
            .DidNotReceive()
            .AddAsync(Arg.Any<SellingPrice>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ComCompanyDesabilitada_DeveRetornarError()
    {
        var product = ProductFactory.CriarProductValido();
        var company = Company.Create("Filial Inativa", CompanyType.Filial, parentCompanyId: 1).Value!;
        company.DisableCompany();
        var command = CriarCommand(companyId: 2);

        _productRepository
            .FirstOrDefaultAsync(command.ProductId, Arg.Any<CancellationToken>())
            .Returns(product);

        _companyRepository
            .FirstOrDefaultAsync(2, Arg.Any<CancellationToken>())
            .Returns(company);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("A Company está desabilitada.", result.Error);

        await _sellingPriceRepository
            .DidNotReceive()
            .AddAsync(Arg.Any<SellingPrice>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Handle_ComCompanyIdZeradoOuNegativo_DeveRetornarError(int companyId)
    {
        var product = ProductFactory.CriarProductValido();
        var command = CriarCommand(companyId: companyId);

        _productRepository
            .FirstOrDefaultAsync(command.ProductId, Arg.Any<CancellationToken>())
            .Returns(product);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id da empresa não pode ser zerado ou negativo.", result.Error);

        await _companyRepository
            .DidNotReceive()
            .FirstOrDefaultAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());

        await _sellingPriceRepository
            .DidNotReceive()
            .AddAsync(Arg.Any<SellingPrice>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ComProductIdInvalido_DeveRetornarError()
    {
        var command = CriarCommand(-1);

        _productRepository
            .FirstOrDefaultAsync(command.ProductId, Arg.Any<CancellationToken>())
            .Returns((Product?)null);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);

        Assert.Equal("O Product não existe ou não encontrado." , result.Error);

        await _productRepository
            .Received(1)
            .FirstOrDefaultAsync(command.ProductId, Arg.Any<CancellationToken>());

        await _companyRepository
            .DidNotReceive()
            .FirstOrDefaultAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());

        await _sellingPriceRepository
            .DidNotReceive()
            .AddAsync(Arg.Any<SellingPrice>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-15.5)]
    public async Task Handle_ComPriceNegativoOuZero_DeveRetornarError(decimal price)
    {
        var product = ProductFactory.CriarProductValido();
        var command = CriarCommand(price: price);

        _productRepository
            .FirstOrDefaultAsync(command.ProductId, Arg.Any<CancellationToken>())
            .Returns(product);

        var result = await _handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);

        Assert.Equal("O preço não pode ser menor ou igual a 0.", result.Error);

        await _productRepository
            .Received(1)
            .FirstOrDefaultAsync(command.ProductId, Arg.Any<CancellationToken>());

        await _companyRepository
            .DidNotReceive()
            .FirstOrDefaultAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());

        await _sellingPriceRepository
            .DidNotReceive()
            .AddAsync(Arg.Any<SellingPrice>(), Arg.Any<CancellationToken>());
    }
}
