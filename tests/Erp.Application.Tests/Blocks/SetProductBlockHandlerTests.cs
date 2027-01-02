using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.Products.SetProductBlock;
using Erp.Application.Tests.Stocks;
using Erp.Application.Tests.Users;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Tests.Blocks;

public sealed class SetProductBlockHandlerTests
{
    private readonly StockScenario _scenario = new();

    private Task<Result> Executar(bool all = false, int[]? companies = null, string? reason = null, int userId = 1,
        int productId = 1, ProductBlockType type = ProductBlockType.Sale)
        => new SetProductBlockHandler(_scenario.Blocks, _scenario.Products, _scenario.Companies, _scenario.Users,
                _scenario.UnitOfWork, Substitute.For<ILogger<SetProductBlockHandler>>())
            .Handle(new SetProductBlockCommand(productId, type, all, companies?.ToList(), reason, userId), CancellationToken.None);

    private IEnumerable<int?> Lojas(ProductBlockType type = ProductBlockType.Sale)
        => _scenario.Blocks.Blocks.Where(b => b.Type == type).Select(b => b.CompanyId).Order();

    [Fact]
    public async Task Handle_AlgumasLojas_DeveGravarUmaPorLojaEmUmaSoOperacao()
    {
        var result = await Executar(companies: [2, 1, 2], reason: " Recolhimento ");

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal([1, 2], Lojas());
        Assert.All(_scenario.Blocks.Blocks, b => Assert.Equal("Recolhimento", b.Reason));
        await _scenario.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_TodasAsLojas_DeveSubstituirAsLojasPorUmRegistroSemLoja()
    {
        _scenario.Blocks.Bloquear(ProductBlockType.Sale, companyId: 2);
        _scenario.Blocks.Bloquear(ProductBlockType.StockEntry, companyId: 2);

        var result = await Executar(all: true);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal([null], Lojas());
        Assert.Equal([2], Lojas(ProductBlockType.StockEntry));
    }

    [Fact]
    public async Task Handle_SemLojas_DeveLiberarSoAqueleTipo()
    {
        _scenario.Blocks.Bloquear(ProductBlockType.Sale);
        _scenario.Blocks.Bloquear(ProductBlockType.StockEntry);

        var result = await Executar(companies: []);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Empty(Lojas());
        Assert.Equal([null], Lojas(ProductBlockType.StockEntry));
    }

    [Fact]
    public async Task Handle_Repetido_DevePreservarQuemBloqueouEQuando()
    {
        _scenario.Users.FirstOrDefaultAsync(2, Arg.Any<CancellationToken>()).Returns(UserTestData.Usuario(2));
        var block = _scenario.Blocks.Bloquear(ProductBlockType.Sale, companyId: 1, reason: "Lote");
        var when = block.CreatedAt;

        var result = await Executar(companies: [1], reason: "Lote", userId: 2);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Same(block, Assert.Single(_scenario.Blocks.Blocks));
        Assert.Equal(1, block.UserId);
        Assert.Equal(when, block.CreatedAt);

        await Executar(companies: [1], reason: "Validade", userId: 2);

        Assert.Equal("Validade", block.Reason);
        Assert.Equal(2, block.UserId);
    }

    [Fact]
    public async Task Handle_TodasJuntoComLojas_DeveRetornarValidation()
    {
        var result = await Executar(all: true, companies: [1]);

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        await _scenario.NaoDeveSalvar();
    }

    [Theory]
    [InlineData(9, 1, 1)]
    [InlineData(1, 9, 1)]
    [InlineData(1, 1, 9)]
    public async Task Handle_ProdutoLojaOuUsuarioInexistente_DeveRetornarNotFound(int productId, int companyId, int userId)
    {
        if (productId != 1)
            _scenario.ComProdutos();

        var result = await Executar(companies: [companyId], userId: userId, productId: productId);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        Assert.Empty(_scenario.Blocks.Blocks);
        await _scenario.NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_LojaDesabilitada_DeveRecusarNovaEManterAExistente()
    {
        _scenario.DesabilitarEmpresa(1);

        Assert.Equal(ErrorType.Validation, (await Executar(companies: [1])).ErrorType);
        await _scenario.NaoDeveSalvar();

        _scenario.Blocks.Bloquear(ProductBlockType.Sale, companyId: 1);

        var result = await Executar(companies: [1, 2]);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal([1, 2], Lojas());
    }

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        UserTestData.FalharAoSalvar(_scenario.UnitOfWork);

        var result = await Executar(all: true);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }
}
