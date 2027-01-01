using NSubstitute;
using Erp.Application.Commands.CashSessions.OpenCashSession;
using Erp.Application.Commands.CashSessions.SupplyCashSession;
using Erp.Application.Commands.CashSessions.WithdrawCashSession;
using Erp.Application.Commands.Options.SaveOptions;
using Erp.Application.Commands.Orders.CancelOrder;
using Erp.Application.Commands.Orders.CheckoutOrder;
using Erp.Application.DTOs.Requests;
using Erp.Application.Tests.Orders;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Tests.CashSessions;

public sealed class AutomaticRegisterTests
{
    private readonly OrderScenario _scenario = new();
    private CashSession? _opened;

    public AutomaticRegisterTests()
    {
        _scenario.CashSessions.When(r => r.Add(Arg.Any<CashSession>())).Do(c => _opened = c.Arg<CashSession>());
    }

    private Task<Result<Erp.Application.DTOs.Responses.OrderResponse>> Vender()
        => new CheckoutOrderHandler(_scenario.Orders, _scenario.Base.Companies, _scenario.Base.Products,
                _scenario.Base.Users, _scenario.CashSessions, _scenario.Base.Ledger,
                _scenario.Base.Blocks, _scenario.Options, _scenario.Base.UnitOfWork,
                OrderScenario.Logger<CheckoutOrderHandler>())
            .Handle(new CheckoutOrderCommand(5, [new(OrderPaymentMethod.Cash, 20m)]), CancellationToken.None);

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Vender_SemCaixa_SoAbreSozinhoSeNaoPerguntaODinheiro(bool ask, bool count)
    {
        _scenario.Opcoes(ask, count);
        _scenario.SemCaixa(1);
        var order = _scenario.PedidoGravado();

        var result = await Vender();

        if (ask)
        {
            Assert.Equal(ErrorType.Conflict, result.ErrorType);
            Assert.Null(_opened);
            return;
        }

        Assert.True(result.IsSuccess, result.Error);
        Assert.NotNull(_opened);
        Assert.Equal((1, 1, false, count),
            (_opened!.UserId, _opened.CompanyId, _opened.OpeningKnown, _opened.CountsOnClose));
        Assert.Same(_opened, order.CashSession);
        await _scenario.Base.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Vender_ComCaixaEmOutraLoja_NaoAbreOutro()
    {
        _scenario.Opcoes(askOpeningCash: false, countCashOnClose: false);
        _scenario.CaixaAberto(9, userId: 1, companyId: 2);
        _scenario.PedidoGravado();

        var result = await Vender();

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Null(_opened);
        await _scenario.Base.NaoDeveSalvar();
    }

    [Fact]
    public async Task Cancelar_VendaSemCaixaAberto_AbreEEstornaNele()
    {
        _scenario.Opcoes(askOpeningCash: false, countCashOnClose: true);
        _scenario.SemCaixa(1);
        _scenario.PedidoGravado(aprovado: true);

        var result = await new CancelOrderHandler(_scenario.Orders, _scenario.Base.Users, _scenario.CashSessions,
                _scenario.Base.Ledger, _scenario.Options, _scenario.Base.UnitOfWork,
                OrderScenario.Logger<CancelOrderHandler>())
            .Handle(new CancelOrderCommand(5, 1, "Desistiu"), CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(CashMovementType.SaleCancellation, Assert.Single(_opened!.Movements).Type);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SuprimentoESangria_SemNumeroDeCaixa_AbremSozinhosSoSeNaoPerguntam(bool ask)
    {
        _scenario.Opcoes(ask, countCashOnClose: true);
        _scenario.SemCaixa(1);

        var supplied = await new SupplyCashSessionHandler(_scenario.CashSessions, _scenario.Base.Users,
                _scenario.Options, _scenario.Base.UnitOfWork, OrderScenario.Logger<SupplyCashSessionHandler>())
            .Handle(new SupplyCashSessionCommand(0, 1, 10m, "Troco", 0, CompanyId: 1), CancellationToken.None);
        var first = _opened;
        _opened = null;
        var withdrawn = await new WithdrawCashSessionHandler(_scenario.CashSessions, _scenario.Base.Users,
                _scenario.Options, _scenario.Base.UnitOfWork, OrderScenario.Logger<WithdrawCashSessionHandler>())
            .Handle(new WithdrawCashSessionCommand(0, 1, 10m, "Cofre", 0, CompanyId: 1), CancellationToken.None);

        // Os dois só falham ao reler o caixa, que o repositório de mentira não devolve.
        Assert.Equal(ask ? ErrorType.Conflict : ErrorType.NotFound, supplied.ErrorType);
        Assert.Equal(ask ? ErrorType.Conflict : ErrorType.NotFound, withdrawn.ErrorType);
        Assert.Equal(ask, first is null);
        Assert.Equal(ask, _opened is null);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Abrir_GuardaSeOFechamentoConta(bool count)
    {
        _scenario.Opcoes(askOpeningCash: true, count);

        await new OpenCashSessionHandler(_scenario.CashSessions, _scenario.Base.Companies, _scenario.Base.Users,
                _scenario.Options, _scenario.Base.UnitOfWork, OrderScenario.Logger<OpenCashSessionHandler>())
            .Handle(new OpenCashSessionCommand(1, 1, 50m), CancellationToken.None);

        Assert.Equal((true, count), (_opened!.OpeningKnown, _opened.CountsOnClose));
    }

    [Fact]
    public async Task GravarOpcoes_CriaALinhaDaLojaEDepoisMudaAMesma()
    {
        var options = Substitute.For<ISystemOptionsRepository>();
        SystemOptions? added = null;
        options.When(r => r.Add(Arg.Any<SystemOptions>())).Do(c => added = c.Arg<SystemOptions>());
        var handler = new SaveOptionsHandler(options, _scenario.Base.Companies, _scenario.Base.UnitOfWork,
            OrderScenario.Logger<SaveOptionsHandler>());

        var first = await handler.Handle(new SaveOptionsCommand(1, true, null), CancellationToken.None);

        Assert.True(first.IsSuccess, first.Error);
        Assert.Equal((1, false), (added!.CompanyId, added.IsGeneral));
        Assert.Equal((true, (bool?)null), (first.Value!.Store!.AskOpeningCash, first.Value.Store.CountCashOnClose));

        options.FindAsync(1, Arg.Any<CancellationToken>()).Returns(((SystemOptions?)null, added));
        var second = await handler.Handle(new SaveOptionsCommand(1, null, true), CancellationToken.None);

        options.Received(1).Add(Arg.Any<SystemOptions>());
        Assert.Equal((false, true), (second.Value!.Effective.AskOpeningCash, second.Value.Effective.CountCashOnClose));
    }

    [Fact]
    public async Task GravarOpcoes_LojaInexistente_NaoGrava()
    {
        var handler = new SaveOptionsHandler(_scenario.Options, _scenario.Base.Companies, _scenario.Base.UnitOfWork,
            OrderScenario.Logger<SaveOptionsHandler>());

        var result = await handler.Handle(new SaveOptionsCommand(99, true, true), CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        await _scenario.Base.NaoDeveSalvar();
    }
}
