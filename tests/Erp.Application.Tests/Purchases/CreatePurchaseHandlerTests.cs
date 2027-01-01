using Microsoft.Extensions.Logging;
using NSubstitute;
using Erp.Application.Commands.Purchases.CreatePurchase;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Tests.Stocks;
using Erp.Application.Tests.Users;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.Purchases;

public sealed class CreatePurchaseHandlerTests
{
    private readonly StockScenario _scenario = new();
    private readonly ISupplierPurchasingRepository _repository = Substitute.For<ISupplierPurchasingRepository>();
    private readonly ISupplierRepository _suppliers = Substitute.For<ISupplierRepository>();
    private readonly Supplier _supplier = Supplier.Create("Fornecedor", "11222333000181", "11999998888", "a@b.com").Value!;

    public CreatePurchaseHandlerTests()
    {
        _suppliers.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(_supplier);
        _repository.ListDetailsByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns([PurchaseTestData.Detalhe()]);
    }

    private Task<Result<CreatedPurchaseResponse>> Executar(int companyId = 1, int supplierId = 1, int userId = 1,
        params PurchaseItemRequest[] items)
        => new CreatePurchaseHandler(_repository, _scenario.Companies, _suppliers, _scenario.Products, _scenario.Users,
                _scenario.Ledger, _scenario.Blocks, _scenario.UnitOfWork, Substitute.For<ILogger<CreatePurchaseHandler>>())
            .Handle(new CreatePurchaseCommand(companyId, supplierId, userId, items.Length == 0 ? [new(1, 3m, 2.50m)] : [.. items]),
                CancellationToken.None);

    private async Task DeveFalhar(Result<CreatedPurchaseResponse> result, ErrorType type)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(type, result.ErrorType);
        _repository.DidNotReceive().Add(Arg.Any<SupplierPurchasing>());
        Assert.Empty(_scenario.Stock.Movements);
        await _scenario.NaoDeveSalvar();
    }

    [Fact]
    public async Task Handle_DadosValidos_DeveRegistrarCompraEEntradaNoEstoque()
    {
        _scenario.ComProdutos(StockScenario.Produto(1), StockScenario.Produto(2, ProductType.Kg));
        var added = new List<SupplierPurchasing>();
        _repository.When(r => r.Add(Arg.Any<SupplierPurchasing>())).Do(c => added.Add(c.Arg<SupplierPurchasing>()));

        var result = await Executar(items: [new(1, 3m, 2.50m), new(2, 0.5m, 0.25m)]);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(7.63m, result.Value!.Total);
        Assert.Equal(7.50m, Assert.Single(result.Value.Items).Total);
        Assert.Equal(2, added.Count);
        Assert.Equal([3m, 0.5m], _scenario.Stock.Added.Select(s => s.Quantity));
        Assert.All(_scenario.Stock.Movements, m => Assert.Equal(StockMovementType.Purchase, m.Type));
        Assert.Equal(added, _scenario.Stock.Movements.Select(m => m.Purchasing!));
        await _scenario.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(9, 1, 1)]
    [InlineData(1, 9, 1)]
    [InlineData(1, 1, 9)]
    public async Task Handle_ReferenciaInexistente_DeveRetornarNotFound(int companyId, int supplierId, int userId)
        => await DeveFalhar(await Executar(companyId, supplierId, userId), ErrorType.NotFound);

    [Fact]
    public async Task Handle_ProdutoInexistenteOuExcluido_DeveRetornarNotFound()
        => await DeveFalhar(await Executar(items: new PurchaseItemRequest(5, 1m, 1m)), ErrorType.NotFound);

    [Fact]
    public async Task Handle_EmpresaDesabilitada_DeveRetornarValidation()
    {
        _scenario.DesabilitarEmpresa(1);

        await DeveFalhar(await Executar(), ErrorType.Validation);
    }

    [Fact]
    public async Task Handle_FornecedorDesabilitado_DeveRetornarValidation()
    {
        _supplier.Disable();

        await DeveFalhar(await Executar(), ErrorType.Validation);
    }

    [Fact]
    public async Task Handle_UsuarioDesabilitado_DeveRetornarValidation()
    {
        _scenario.DesabilitarUsuario();

        await DeveFalhar(await Executar(), ErrorType.Validation);
    }

    [Fact]
    public async Task Handle_SemItens_DeveRetornarValidation()
    {
        var result = await new CreatePurchaseHandler(_repository, _scenario.Companies, _suppliers, _scenario.Products,
                _scenario.Users, _scenario.Ledger, _scenario.Blocks, _scenario.UnitOfWork, Substitute.For<ILogger<CreatePurchaseHandler>>())
            .Handle(new CreatePurchaseCommand(1, 1, 1, []), CancellationToken.None);

        await DeveFalhar(result, ErrorType.Validation);
    }

    [Fact]
    public async Task Handle_ProdutoRepetido_DeveRetornarValidation()
        => await DeveFalhar(await Executar(items: [new(1, 1m, 1m), new(1, 2m, 1m)]), ErrorType.Validation);

    [Fact]
    public async Task Handle_FracaoEmProdutoUnitario_DeveRetornarValidation()
        => await DeveFalhar(await Executar(items: new PurchaseItemRequest(1, 1.5m, 1m)), ErrorType.Validation);

    [Fact]
    public async Task Handle_PrecoZerado_DeveRetornarValidation()
        => await DeveFalhar(await Executar(items: new PurchaseItemRequest(1, 1m, 0m)), ErrorType.Validation);

    [Fact]
    public async Task Handle_FalhaAoSalvar_DeveRepassarErro()
    {
        UserTestData.FalharAoSalvar(_scenario.UnitOfWork);

        var result = await Executar();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await _repository.DidNotReceive()
            .ListDetailsByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>());
    }
}
