using NSubstitute;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Tests.Stocks;
using Erp.Application.Tests.Users;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Tests.Receipts;

public sealed class ReceiptHandlerTests
{
    private readonly ReceiptScenario _scenario = new();

    private async Task DeveRecusar(Result<ReceiptResponse> result, ErrorType type)
    {
        Assert.True(result.IsFailure, "deveria recusar");
        Assert.Equal(type, result.ErrorType);
        Assert.Empty(_scenario.Receipts.Receipts);
        await _scenario.Base.NaoDeveSalvar();
    }

    private async Task NadaNoEstoque()
    {
        Assert.Empty(_scenario.Base.Stock.Movements);
        Assert.Empty(_scenario.Purchases);
        await Task.CompletedTask;
    }

    private async Task<ReceiptResponse> Lancar(SaveReceiptRequest? data = null)
    {
        var saved = await _scenario.Save(data ?? ReceiptScenario.Nota());
        Assert.True(saved.IsSuccess, saved.Error);
        return saved.Value!;
    }

    private static void Ok<T>(Result<T> result) => Assert.True(result.IsSuccess, result.Error);

    [Fact]
    public async Task Lancar_NaoMexeNoEstoque_EReenvioNaoCriaOutra()
    {
        var data = ReceiptScenario.Nota();

        var first = await Lancar(data);
        var again = await Lancar(data);

        Assert.Equal(first.Id, again.Id);
        Assert.Single(_scenario.Receipts.Receipts);
        Assert.Equal(GoodsReceiptStatus.Draft, first.Status);
        Assert.Equal(7.50m, first.Total);
        await NadaNoEstoque();
    }

    [Theory]
    [InlineData(9, 1, 1)]
    [InlineData(1, 9, 1)]
    [InlineData(1, 1, 9)]
    public async Task Lancar_ReferenciaInexistente_DeveRetornarNotFound(int companyId, int supplierId, int userId)
        => await DeveRecusar(await _scenario.Save(ReceiptScenario.Nota() with
        {
            CompanyId = companyId,
            SupplierId = supplierId,
            UserId = userId
        }), ErrorType.NotFound);

    [Fact]
    public async Task Lancar_ProdutoInexistente_DeveRetornarNotFound()
        => await DeveRecusar(await _scenario.Save(ReceiptScenario.Nota(new ReceiptItemRequest(5, 1m, 1m))), ErrorType.NotFound);

    [Fact]
    public async Task Lancar_LojaFornecedorOuOperadorDesativados_DeveRecusar()
    {
        _scenario.Supplier.Disable();
        await DeveRecusar(await _scenario.Save(ReceiptScenario.Nota()), ErrorType.Validation);
        _scenario.Supplier.Enable();

        _scenario.Base.DesabilitarEmpresa(1);
        await DeveRecusar(await _scenario.Save(ReceiptScenario.Nota()), ErrorType.Validation);

        _scenario.Base.DesabilitarUsuario();
        await DeveRecusar(await _scenario.Save(ReceiptScenario.Nota()), ErrorType.Validation);
    }

    [Theory]
    [InlineData(1.5, 1)]
    [InlineData(1, 0)]
    public async Task Lancar_FracaoEmProdutoUnitarioOuPrecoZerado_DeveRecusar(double quantity, double price)
        => await DeveRecusar(await _scenario.Save(ReceiptScenario.Nota(
            new ReceiptItemRequest(1, (decimal)quantity, (decimal)price))), ErrorType.Validation);

    [Fact]
    public async Task Lancar_MesmoNumeroDoFornecedor_RecusaAteCancelar()
    {
        await Lancar();

        var repeated = await _scenario.Save(ReceiptScenario.Nota() with { Number = "0004512" });

        Assert.Equal(ErrorType.Conflict, repeated.ErrorType);
        Ok(await _scenario.Cancel());
        Ok(await _scenario.Save(ReceiptScenario.Nota()));
    }

    [Fact]
    public async Task Lancar_FalhaAoSalvar_RepassaOErro()
    {
        UserTestData.FalharAoSalvar(_scenario.Base.UnitOfWork);

        var result = await _scenario.Save(ReceiptScenario.Nota());

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public async Task Concluir_ComConferenciaExigida_RecusaRascunhoENotaAindaNaoContada()
    {
        await Lancar();

        Assert.Equal(ErrorType.Conflict, (await _scenario.Complete()).ErrorType);
        Ok(await _scenario.Send());
        Assert.Equal(ErrorType.Conflict, (await _scenario.Complete()).ErrorType);
        await NadaNoEstoque();
    }

    [Fact]
    public async Task Concluir_SemConferencia_DaEntradaUmaVezPeloLedger()
    {
        _scenario.SemConferencia();
        await Lancar(ReceiptScenario.Nota(new(1, 3m, 2.50m), new(2, 4m, 10m), new(1, 2m, 2.50m)) with { Freight = 1m });

        Ok(await _scenario.Complete());
        var again = await _scenario.Complete();

        Assert.Equal(ErrorType.Conflict, again.ErrorType);
        Assert.Equal(5m, _scenario.Saldo()!.Quantity);
        Assert.Equal(4m, _scenario.Saldo(2)!.Quantity);
        // Um produto repetido na nota vira uma compra só, e os valores fecham com o total dela.
        Assert.Equal(2, _scenario.Purchases.Count);
        Assert.Equal(53.50m, _scenario.Purchases.Sum(p => p.RealTotal));
        Assert.All(_scenario.Base.Stock.Movements, m => Assert.Equal(StockMovementType.Purchase, m.Type));
        Assert.Equal(_scenario.Purchases, _scenario.Base.Stock.Movements.Select(m => m.Purchasing!));
    }

    [Fact]
    public async Task Concluir_EntradaBloqueada_Recusa()
    {
        _scenario.SemConferencia();
        _scenario.Bloquear(1, "Fornecedor suspenso");
        await Lancar();

        var result = await _scenario.Complete();

        Assert.Equal("A entrada de 'Produto 1' no estoque está bloqueada nesta loja. Motivo: Fornecedor suspenso.",
            result.Error);
        await NadaNoEstoque();
    }

    [Fact]
    public async Task Concluir_VersaoAntigaDaTela_Recusa()
    {
        _scenario.SemConferencia();
        await Lancar();

        var result = await _scenario.Complete(version: 7);

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        await NadaNoEstoque();
    }

    [Fact]
    public async Task Leitura_RepetidaComOMesmoId_NaoSomaDeNovo_EDuasPessoasSomam()
    {
        await Lancar();
        Ok(await _scenario.Send());
        var id = Guid.NewGuid();

        var first = await _scenario.Read(productId: 1, quantity: 1, id: id);
        var repeated = await _scenario.Read(productId: 1, quantity: 1, id: id);
        var other = await _scenario.Read(productId: 1, quantity: 2);

        Assert.Equal(1m, first.Value!.Item.Counted);
        Assert.Equal(1m, repeated.Value!.Item.Counted);
        Assert.Equal(3m, other.Value!.Item.Counted);
        Assert.Equal(2, _scenario.Receipts.Reads.Count);
    }

    [Fact]
    public async Task Leitura_TotalDigitadoSobreNumeroQueMudou_Recusa_ENaoFicaNegativa()
    {
        await Lancar();
        Ok(await _scenario.Send());
        await _scenario.Read(productId: 1, quantity: 5);

        Assert.Equal(ErrorType.Conflict, (await _scenario.Read(productId: 1, quantity: 1, expected: 3)).ErrorType);
        Assert.True((await _scenario.Read(productId: 1, quantity: -6)).IsFailure);
        Assert.True((await _scenario.Read(productId: 1, damaged: 6)).IsFailure);
        Ok(await _scenario.Read(productId: 1, quantity: 1, expected: 5));
    }

    [Fact]
    public async Task Contagem_QueBate_FicaConferida_EConcluiSemDecisao()
    {
        await Lancar();
        Ok(await _scenario.Send());
        await _scenario.Read(productId: 1, quantity: 3);

        Assert.True((await _scenario.Finish()).IsSuccess);
        // O pedido repetido depois de uma resposta perdida não faz nada.
        Assert.True((await _scenario.Finish()).IsSuccess);
        Assert.Equal(GoodsReceiptStatus.Counted, _scenario.Receipts.Receipts[0].Status);
        Assert.Equal(ErrorType.Conflict, (await _scenario.Read(productId: 1, quantity: 1)).ErrorType);
        await NadaNoEstoque();

        Ok(await _scenario.Complete());
        Assert.Equal(3m, _scenario.Saldo()!.Quantity);
    }

    [Fact]
    public async Task Diferencas_ExigemDecisao_EEntraSoOQueEstaBom()
    {
        await Lancar(ReceiptScenario.Nota(new(1, 10m, 2m), new(2, 4m, 5m)) with { Freight = 4m });
        Ok(await _scenario.Send());
        await _scenario.Read(productId: 1, quantity: 9);
        await _scenario.Read(productId: 1, damaged: 2);
        await _scenario.Read(productId: 2, quantity: 6);
        Assert.True((await _scenario.Finish()).IsSuccess);
        Assert.Equal(GoodsReceiptStatus.Divergent, _scenario.Receipts.Receipts[0].Status);

        Assert.Equal(ErrorType.Conflict, (await _scenario.Complete()).ErrorType);
        Assert.True((await _scenario.Resolve(ReceiptDecisionAction.Accept, 1)).IsFailure);
        var first = await _scenario.Resolve(ReceiptDecisionAction.Accept, 1, "Avaria e falta");
        Ok(first);
        // Faltam 3 em boas condições, a 2,00 cada: o frete não se cobra.
        Assert.Equal(6m, first.Value!.ChargeTotal);
        Assert.Equal(ErrorType.Conflict, (await _scenario.Complete()).ErrorType);
        Ok(await _scenario.Resolve(ReceiptDecisionAction.Accept, 2, "Veio a mais", cost: 1.25m));
        Ok(await _scenario.Complete());

        Assert.Equal(7m, _scenario.Saldo()!.Quantity);
        Assert.Equal(6m, _scenario.Saldo(2)!.Quantity);
        // A falta não muda o custo por unidade da nota: (20 + 2) ÷ 10.
        Assert.Equal(2.2m, _scenario.Saldo()!.RealCost);
        Assert.Equal([15.40m, 22m, 2.50m], _scenario.Purchases.Select(p => p.RealTotal));
    }

    [Fact]
    public async Task ForaDaNotaENaoIdentificado_SoEntramComDecisao()
    {
        await Lancar();
        Ok(await _scenario.Send());
        await _scenario.Read(productId: 1, quantity: 3);
        await _scenario.Read(productId: 2, quantity: 12);
        var unknown = await _scenario.Read(code: "999999999999");
        Assert.Null(unknown.Value!.Item.ProductId);
        Assert.Equal("999999999999", unknown.Value.Item.Code);
        Assert.True((await _scenario.Finish()).IsSuccess);

        Ok(await _scenario.Resolve(ReceiptDecisionAction.Enter, 2));
        Assert.Equal(ErrorType.Conflict, (await _scenario.Complete()).ErrorType);
        Ok(await _scenario.Resolve(ReceiptDecisionAction.Return, code: "999999999999"));
        Ok(await _scenario.Complete());

        Assert.Equal(12m, _scenario.Saldo(2)!.Quantity);
        // Sem custo informado, o item de fora entra sem mexer na média nem gerar compra.
        Assert.Null(_scenario.Saldo(2)!.RealCost);
        Assert.Single(_scenario.Purchases);
    }

    [Fact]
    public async Task CodigoLigadoAUmProduto_SomaNaContagemDele()
    {
        await Lancar();
        Ok(await _scenario.Send());
        await _scenario.Read(productId: 1, quantity: 2);
        await _scenario.Read(code: "999999999999");
        Assert.True((await _scenario.Finish()).IsSuccess);

        var linked = await _scenario.Resolve(ReceiptDecisionAction.Link, code: "999999999999", linked: 1);

        Ok(linked);
        var line = Assert.Single(linked.Value!.Lines);
        Assert.Equal(3m, line.Counted);
        Ok(await _scenario.Complete());
        Assert.Equal(3m, _scenario.Saldo()!.Quantity);
    }

    [Fact]
    public async Task Recontar_GuardaAContagemAnterior_ERecusaLeituraDaContagemVelha()
    {
        await Lancar();
        Ok(await _scenario.Send());
        await _scenario.Read(productId: 1, quantity: 2);
        Assert.True((await _scenario.Finish()).IsSuccess);

        var recount = await _scenario.Recount();

        Ok(recount);
        Assert.Equal(2m, Assert.Single(Assert.Single(recount.Value!.PreviousCounts).Lines).Counted);
        Assert.Equal(ErrorType.Conflict, (await _scenario.Read(productId: 1, quantity: 1)).ErrorType);
        var read = await _scenario.Read(productId: 1, quantity: 3, round: 2);
        Assert.Equal(3m, read.Value!.Item.Counted);
        Assert.True((await _scenario.Finish(round: 1)).IsFailure);
        Assert.True((await _scenario.Finish(round: 2)).IsSuccess);
    }

    [Fact]
    public async Task Estornar_TiraDoEstoque_RestauraOCusto_EGuardaOHistorico()
    {
        _scenario.SemConferencia();
        var stock = _scenario.Base.Stock.Com(1, 1, 0);
        stock.ApplyMovement(10, new StockCost(2, 2));
        await Lancar(ReceiptScenario.Nota(new ReceiptItemRequest(1, 10m, 4m)));
        Ok(await _scenario.Complete());
        Assert.Equal(3m, stock.RealCost);
        // Vendeu 5 depois: a saída não muda a média.
        stock.ApplyMovement(-5);

        var reversed = await _scenario.Reverse();

        Ok(reversed);
        Assert.Equal((5m, 2m), (stock.Quantity, stock.RealCost!.Value));
        Assert.Equal(StockMovementType.PurchaseReversal, _scenario.Base.Stock.Movements[^1].Type);
        Assert.Equal(-10m, _scenario.Base.Stock.Movements[^1].Quantity);
        Assert.Equal([GoodsReceiptEventType.Created, GoodsReceiptEventType.Completed, GoodsReceiptEventType.Reversed],
            reversed.Value!.Events.Select(e => e.Type));
        Assert.Single(_scenario.Purchases);
        Assert.True((await _scenario.Reverse()).IsFailure);
    }

    [Fact]
    public async Task Estornar_ComOutraEntradaDepois_TiraOValorDaEstornada()
    {
        _scenario.SemConferencia();
        var stock = _scenario.Base.Stock.Com(1, 1, 0);
        stock.ApplyMovement(10, new StockCost(2, 2));
        await Lancar(ReceiptScenario.Nota(new ReceiptItemRequest(1, 10m, 4m)));
        Ok(await _scenario.Complete());
        stock.ApplyMovement(20, new StockCost(6, 6));
        _scenario.Receipts.LaterEntries.Add(1);

        Ok(await _scenario.Reverse());

        // 40 × 4,50 − 10 × 4,00 = 140, em 30 unidades.
        Assert.Equal((30m, 4.6667m), (stock.Quantity, stock.RealCost!.Value));
    }

    [Fact]
    public async Task Estornar_SemSaldo_RecusaExplicando()
    {
        _scenario.SemConferencia();
        await Lancar();
        Ok(await _scenario.Complete());
        _scenario.Saldo()!.ApplyMovement(-1);

        var result = await _scenario.Reverse();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.StartsWith("Não há saldo para estornar. 'Produto 1' tem 2 e a nota deu entrada em 3.", result.Error);
        Assert.Equal(2m, _scenario.Saldo()!.Quantity);
    }
}
