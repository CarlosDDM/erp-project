using NSubstitute;
using Erp.Application.Commands.CashSessions.CloseCashSession;
using Erp.Application.Commands.CashSessions.OpenCashSession;
using Erp.Application.Commands.CashSessions.SupplyCashSession;
using Erp.Application.Commands.CashSessions.WithdrawCashSession;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.CashSessions.FindAllCashSession;
using Erp.Application.Queries.CashSessions.FindCashSession;
using Erp.Application.Queries.CashSessions.FindCurrentCashSession;
using Erp.Application.Tests.Orders;
using Erp.Application.Tests.Users;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.CashSessions;

public sealed class CashSessionHandlerTests
{
    private readonly OrderScenario _scenario = new();
    private ICashSessionRepository Repository => _scenario.CashSessions;
    private CashSession Caixa => _scenario.Caixa;

    public CashSessionHandlerTests()
    {
        Repository.FindForUpdateAsync(3, Arg.Any<CancellationToken>()).Returns(Caixa);
        Repository.FindDetailAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(Detalhe());
    }

    private static CashSessionDetail Detalhe(CashSessionStatus status = CashSessionStatus.Open) => new(
        new CashSessionSummary(3, 1, "Matriz", 1, "Carlos", 100m, status, DateTime.UtcNow, null, null, null, null, null),
        [new CashMovementDetail(1, 1, "Carlos", CashMovementType.Supply, OrderPaymentMethod.Cash, 10m, null, null,
            "Troco", DateTime.UtcNow)],
        [new CashClosingDetail(OrderPaymentMethod.Cash, 110m, 100m), new CashClosingDetail(OrderPaymentMethod.Pix, 0m, 3m)]);

    private Task<Result<CashSessionResponse>> Abrir(int companyId = 1, int userId = 1, decimal amount = 50m)
        => new OpenCashSessionHandler(Repository, _scenario.Base.Companies, _scenario.Base.Users,
                _scenario.Options, _scenario.Base.UnitOfWork, OrderScenario.Logger<OpenCashSessionHandler>())
            .Handle(new OpenCashSessionCommand(companyId, userId, amount), CancellationToken.None);

    private Task<Result<CashSessionResponse>> Suprir(int id = 3, int userId = 1, decimal amount = 10m, int? expected = null)
        => new SupplyCashSessionHandler(Repository, _scenario.Base.Users, _scenario.Options, _scenario.Base.UnitOfWork,
                OrderScenario.Logger<SupplyCashSessionHandler>())
            .Handle(new SupplyCashSessionCommand(id, userId, amount, "Troco", expected), CancellationToken.None);

    private Task<Result<CashSessionResponse>> Sangrar(int id = 3, int userId = 1, decimal amount = 10m, int? expected = null)
        => new WithdrawCashSessionHandler(Repository, _scenario.Base.Users, _scenario.Options, _scenario.Base.UnitOfWork,
                OrderScenario.Logger<WithdrawCashSessionHandler>())
            .Handle(new WithdrawCashSessionCommand(id, userId, amount, "Cofre", expected), CancellationToken.None);

    private Task<Result<CashSessionResponse>> Fechar(int id = 3, int userId = 1, decimal cash = 100m)
        => new CloseCashSessionHandler(Repository, _scenario.Base.Users, _scenario.Base.UnitOfWork,
                OrderScenario.Logger<CloseCashSessionHandler>())
            .Handle(new CloseCashSessionCommand(id, userId, [new CashCountRequest(OrderPaymentMethod.Cash, cash)]),
                CancellationToken.None);

    private Task Salvou() => _scenario.Base.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

    private async Task DeveFalhar(Result<CashSessionResponse> result, ErrorType type)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(type, result.ErrorType);
        Repository.DidNotReceive().Add(Arg.Any<CashSession>());
        await _scenario.Base.NaoDeveSalvar();
    }

    [Fact]
    public async Task Abrir_DadosValidos_DeveAdicionarESalvar()
    {
        var result = await Abrir();

        Assert.True(result.IsSuccess, result.Error);
        Repository.Received(1).Add(Arg.Is<CashSession>(s => s.UserId == 1 && s.CompanyId == 1 && s.OpeningAmount == 50m));
        await Salvou();
    }

    [Fact]
    public async Task Abrir_UsuarioComCaixaAberto_DeveRetornarConflict()
    {
        Repository.FindOpenIdAsync(1, Arg.Any<CancellationToken>()).Returns(3);

        await DeveFalhar(await Abrir(), ErrorType.Conflict);
    }

    [Fact]
    public async Task Abrir_EmpresaOuUsuarioInexistenteOuDadosInvalidos_DeveFalhar()
    {
        await DeveFalhar(await Abrir(companyId: 99), ErrorType.NotFound);
        await DeveFalhar(await Abrir(userId: 99), ErrorType.NotFound);
        await DeveFalhar(await Abrir(amount: -1m), ErrorType.Validation);

        _scenario.Base.DesabilitarUsuario();
        await DeveFalhar(await Abrir(), ErrorType.Validation);
    }

    [Fact]
    public async Task Abrir_FalhaAoSalvar_DeveRepassarErro()
    {
        UserTestData.FalharAoSalvar(_scenario.Base.UnitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Abrir()).ErrorType);
        await Repository.DidNotReceive().FindDetailAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SuprimentoESangria_DadosValidos_DevemMovimentarESalvar()
    {
        Assert.True((await Suprir()).IsSuccess);
        Assert.True((await Sangrar(amount: 110m)).IsSuccess);

        Assert.Equal([CashMovementType.Supply, CashMovementType.Withdrawal], Caixa.Movements.Select(m => m.Type));
        await _scenario.Base.UnitOfWork.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SuprimentoESangria_RepetidosDepoisDeGravados_DevemSerRecusados()
    {
        Assert.True((await Suprir(expected: 0)).IsSuccess);

        // A mesma gravação, que demorou e chegou de novo, ainda conta zero movimentações.
        var repetido = await Suprir(expected: 0);
        var sangria = await Sangrar(expected: 0);

        Assert.Equal(ErrorType.Conflict, repetido.ErrorType);
        Assert.Equal(ErrorType.Conflict, sangria.ErrorType);
        Assert.Single(Caixa.Movements);
        Assert.True((await Sangrar(expected: 1)).IsSuccess);
    }

    [Fact]
    public async Task Sangria_MaiorQueODinheiroComVendas_DeveRetornarConflict()
    {
        _scenario.Vendas[OrderPaymentMethod.Cash] = 20m;

        await DeveFalhar(await Sangrar(amount: 120.01m), ErrorType.Conflict);
        Assert.True((await Sangrar(amount: 120m)).IsSuccess);
    }

    [Fact]
    public async Task Operacoes_CaixaOuUsuarioInexistente_DevemRetornarNotFound()
    {
        await DeveFalhar(await Suprir(id: 9), ErrorType.NotFound);
        await DeveFalhar(await Sangrar(id: 9), ErrorType.NotFound);
        await DeveFalhar(await Fechar(id: 9), ErrorType.NotFound);
        await DeveFalhar(await Suprir(userId: 99), ErrorType.NotFound);
        await DeveFalhar(await Sangrar(userId: 99), ErrorType.NotFound);
        await DeveFalhar(await Fechar(userId: 99), ErrorType.NotFound);
    }

    [Fact]
    public async Task Operacoes_CaixaFechado_DevemRetornarConflict()
    {
        Caixa.Close(1, [new(OrderPaymentMethod.Cash, 100m)], null, _scenario.Vendas);

        await DeveFalhar(await Suprir(), ErrorType.Conflict);
        await DeveFalhar(await Sangrar(), ErrorType.Conflict);
        await DeveFalhar(await Fechar(), ErrorType.Conflict);
    }

    [Fact]
    public async Task Operacoes_FalhaAoSalvar_DevemRepassarErro()
    {
        UserTestData.FalharAoSalvar(_scenario.Base.UnitOfWork);

        Assert.Equal(ErrorType.Conflict, (await Suprir()).ErrorType);
        Assert.Equal(ErrorType.Conflict, (await Sangrar()).ErrorType);
        Assert.Equal(ErrorType.Conflict, (await Fechar()).ErrorType);
    }

    [Fact]
    public async Task Fechar_ComVendas_DeveCarregarACaixaAntesDosTotaisESalvar()
    {
        _scenario.Vendas[OrderPaymentMethod.Cash] = 20m;

        var result = await Fechar(cash: 119m);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(-1m, Caixa.Closings.Sum(c => c.Difference));
        Received.InOrder(() =>
        {
            Repository.FindForUpdateAsync(3, Arg.Any<CancellationToken>());
            Repository.SumSalesAsync(3, Arg.Any<CancellationToken>());
        });
        await Salvou();
    }

    [Fact]
    public async Task Fechar_FormaEsperadaNaoInformada_DeveRetornarValidation()
    {
        _scenario.Vendas[OrderPaymentMethod.Pix] = 20m;

        var result = await Fechar();

        Assert.Contains("Pix", result.Error);
        Assert.DoesNotContain("20", result.Error);
        await DeveFalhar(result, ErrorType.Validation);
    }

    private Task<Result<CashSessionResponse>> Buscar(int id)
        => new FindCashSessionHandler(Repository, OrderScenario.Logger<FindCashSessionHandler>())
            .Handle(new FindCashSessionQuery(id), CancellationToken.None);

    [Fact]
    public async Task Buscar_CaixaAberto_NaoDeveExporConferencia()
    {
        var result = await Buscar(3);

        Assert.Single(result.Value!.Movements);
        Assert.Empty(result.Value!.Closings);
        Assert.Null(result.Value!.TotalDifference);
    }

    [Fact]
    public async Task Buscar_CaixaFechado_DeveTrazerConferenciaETotalDaDiferenca()
    {
        Repository.FindDetailAsync(3, Arg.Any<CancellationToken>()).Returns(Detalhe(CashSessionStatus.Closed));

        var result = await Buscar(3);

        Assert.Equal(2, result.Value!.Closings.Count);
        Assert.Equal(-7m, result.Value!.TotalDifference);
    }

    [Fact]
    public async Task Buscar_Inexistente_DeveRetornarNotFound()
    {
        Repository.FindDetailAsync(8, Arg.Any<CancellationToken>()).Returns((CashSessionDetail?)null);

        Assert.Equal(ErrorType.NotFound, (await Buscar(8)).ErrorType);
    }

    [Fact]
    public async Task BuscarAtual_ComESemCaixaAberto_DeveRetornarDadosOuNotFound()
    {
        var handler = new FindCurrentCashSessionHandler(Repository,
            OrderScenario.Logger<FindCurrentCashSessionHandler>());
        Repository.FindOpenIdAsync(1, Arg.Any<CancellationToken>()).Returns(3);
        Repository.FindOpenIdAsync(2, Arg.Any<CancellationToken>()).Returns((int?)null);

        var found = await handler.Handle(new FindCurrentCashSessionQuery(1), CancellationToken.None);
        var missing = await handler.Handle(new FindCurrentCashSessionQuery(2), CancellationToken.None);

        Assert.Equal(3, found.Value!.Id);
        Assert.Equal(ErrorType.NotFound, missing.ErrorType);
    }

    [Fact]
    public async Task Listar_ComFiltros_DeveConverterDatasParaUtc()
    {
        var from = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromHours(-3));
        Repository.ListAllAsync(2, 10, 1, 1, CashSessionStatus.Open, from.UtcDateTime, null, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<CashSessionSummary>([Detalhe().Session with { TotalDifference = -1.5m }], 2, 10, 11));

        var result = await new FindAllCashSessionHandler(Repository, OrderScenario.Logger<FindAllCashSessionHandler>())
            .Handle(new FindAllCashSessionQuery
            {
                Page = 2, PageSize = 10, CompanyId = 1, UserId = 1, Status = CashSessionStatus.Open, From = from
            }, CancellationToken.None);

        Assert.Equal(3, Assert.Single(result.Value!.Items).Id);
        Assert.Equal(-1.5m, result.Value!.Items[0].TotalDifference);
        Assert.Equal(11, result.Value!.TotalCount);
    }
}
