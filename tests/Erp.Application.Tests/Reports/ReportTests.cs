using MediatR;
using NSubstitute;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Reports.AbcReport;
using Erp.Application.Queries.Reports.InventoryReport;
using Erp.Application.Queries.Reports.SalesReport;
using Erp.Application.Services;
using Erp.Application.Tests.Pricing;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.Reports;

public sealed class ReportTests
{
    private readonly IReportRepository _repository = Substitute.For<IReportRepository>();
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();

    public ReportTests() => _categories.ListAllAsync(Arg.Any<CancellationToken>()).Returns(PricingTests.Arvore());

    private async Task<Result<SalesReportResponse>> Vendas(SalesGroupBy groupBy, SalesReportFilter? filter, params SalesAggregate[] vendas)
    {
        _repository.SumSalesAsync(default, default!, default!, default).ReturnsForAnyArgs(vendas.ToList());
        return await new SalesReportHandler(_repository, _categories, new StoreCalendar())
            .Handle(new SalesReportQuery(groupBy, filter ?? new SalesReportFilter()), default);
    }

    private static SalesAggregate Venda(int? id, decimal receita, decimal custo, decimal quantidade = 1, decimal semCusto = 0)
        => new() { Id = id, Name = $"Item {id}", Quantity = quantidade, Revenue = receita, NetCost = custo, RevenueWithoutCost = semCusto };

    [Fact]
    public async Task Vendas_PorSecao_DeveSomarOsNiveisAbaixo()
    {
        var report = (await Vendas(SalesGroupBy.Section, null,
            Venda(3, 60, 30, 3), Venda(2, 20, 10), Venda(1, 15, 5), Venda(null, 5, 5))).Value!;

        Assert.Equal(["Mercearia > Bebidas", "Sem seção"], report.Rows.Select(r => r.Name));
        Assert.Equal(80, report.Rows[0].Revenue);
        Assert.Equal(80, report.Rows[0].RevenuePercent);
        Assert.Equal(4, report.Rows[0].Quantity);
        Assert.Equal(50, report.Rows[0].MarginPercent);
        Assert.Equal(100, report.Rows[0].MarkupPercent);
        Assert.Equal(100, report.Total.Revenue);
        Assert.Equal(50, report.Total.Profit);
    }

    [Fact]
    public async Task Vendas_PorProduto_DeveInformarACategoriaParaACorDoDepartamento()
    {
        var report = (await Vendas(SalesGroupBy.Product, null,
            new SalesAggregate { Id = 7, Name = "Suco", CategoryId = 3, Revenue = 10 })).Value!;

        Assert.Equal(3, Assert.Single(report.Rows).CategoryId);
        Assert.Null(report.Total.CategoryId);
    }

    [Fact]
    public async Task Vendas_SemCusto_NaoDeveInventarLucro()
    {
        var report = (await Vendas(SalesGroupBy.Product, null, Venda(1, 100, 0, semCusto: 100), Venda(2, 50, 40))).Value!;

        Assert.Null(report.Rows[0].Profit);
        Assert.Null(report.Rows[0].MarginPercent);
        Assert.Equal(10, report.Total.Profit);
        Assert.Equal(20, report.Total.MarginPercent);
        Assert.Equal(100, report.Total.RevenueWithoutCost);
    }

    [Fact]
    public async Task Vendas_PorMes_DeveJuntarOsDiasEmOrdem()
    {
        SalesAggregate Dia(int mes, int dia) => new() { Day = new DateTime(2026, mes, dia), Revenue = 10 };

        var report = (await Vendas(SalesGroupBy.Month, null, Dia(12, 1), Dia(2, 3), Dia(2, 9))).Value!;

        Assert.Equal([("2026-02", 20m), ("2026-12", 10m)], report.Rows.Select(r => (r.Name, r.Revenue)));
    }

    [Fact]
    public async Task Vendas_Periodo_DeveUsarODiaDaLojaEIncluirOUltimo()
    {
        await Vendas(SalesGroupBy.Product,
            new SalesReportFilter { From = new(2026, 12, 1), To = new(2026, 12, 31), CategoryId = 2 });

        await _repository.Received().SumSalesAsync(SalesDimension.Product, Arg.Is<SalesFilter>(f =>
            f.From == new DateTime(2026, 12, 1, 3, 0, 0) && f.To == new DateTime(2027, 1, 1, 3, 0, 0)
            && f.CategoryIds!.Order().SequenceEqual(new[] { 2, 3 })), "America/Sao_Paulo", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Vendas_CategoriaInexistente_DeveRetornarNotFound()
        => Assert.Equal(ErrorType.NotFound, (await Vendas(SalesGroupBy.Product, new SalesReportFilter { CategoryId = 99 })).ErrorType);

    [Fact]
    public async Task Vendas_SemMovimento_NaoDeveDividirPorZero()
    {
        var report = (await Vendas(SalesGroupBy.Product, null)).Value!;

        Assert.Empty(report.Rows);
        Assert.Null(report.Total.RevenuePercent);
    }

    [Fact]
    public void Calendario_MeiaNoiteInexistente_DeveComecarUmaHoraDepois()
        => Assert.Equal(new DateTime(2018, 11, 4, 3, 0, 0), new StoreCalendar().StartOfDay(new DateOnly(2018, 11, 4)));

    private static async Task<AbcReportResponse> Abc(AbcMetric metric, params SalesReportRow[] rows)
    {
        var sender = Substitute.For<ISender>();
        sender.Send(Arg.Any<SalesReportQuery>(), Arg.Any<CancellationToken>()).Returns(Result<SalesReportResponse>.Ok(
            new SalesReportResponse(SalesGroupBy.Product, null, null, Linha("Total", 0), [.. rows])));

        return (await new AbcReportHandler(sender).Handle(
            new AbcReportQuery(metric, SalesGroupBy.Product, 80, 95, new SalesReportFilter()), default)).Value!;
    }

    private static SalesReportRow Linha(string nome, decimal receita, decimal? lucro = null)
        => new(null, nome, 1, null, receita, null, 0, lucro, null, null, null, 0);

    [Fact]
    public async Task Abc_DeveClassificarPeloAcumulado()
    {
        var report = await Abc(AbcMetric.Revenue, Linha("d", 5), Linha("a", 70), Linha("c", 10), Linha("b", 15), Linha("z", 0));

        Assert.Equal(["A", "A", "B", "C", "C"], report.Rows.Select(r => r.Class));
        Assert.Equal([70m, 85m, 95m, 100m, 100m], report.Rows.Select(r => r.AccumulatedPercent!.Value));
        Assert.Equal(85, report.Classes[0].Value);
    }

    [Fact]
    public async Task Abc_ItemUnico_DeveSerClasseA()
        => Assert.Equal("A", Assert.Single((await Abc(AbcMetric.Revenue, Linha("a", 10))).Rows).Class);

    [Fact]
    public async Task Abc_PorLucro_DeveTratarPrejuizoEFaltaDeCusto()
    {
        var report = await Abc(AbcMetric.Profit, Linha("sem custo", 500), Linha("prejuizo", 10, -5), Linha("bom", 10, 20));

        Assert.Equal(["A", "C", null], report.Rows.Select(r => r.Class));
        Assert.Equal(20, report.Total);
    }

    [Fact]
    public async Task Estoque_DeveCalcularCustosRealLiquidoEFinanceiro()
    {
        // 10 un. paradas há 60 dias, a 2% ao mês: 120 x 2% x 2 = 4,80.
        _repository.ListStockPositionsAsync(default, default, default).ReturnsForAnyArgs(
        [
            new StockPosition(1, "Cola", "X", 3, 1, "Matriz", 10, 12, 10, DateTime.UtcNow.AddDays(-60), 15),
            new StockPosition(2, "Solto", null, null, 1, "Matriz", 5, null, null, null, null)
        ]);

        var report = (await new InventoryReportHandler(_repository, _categories)
            .Handle(new InventoryReportQuery(InventoryGroupBy.Department, null, null, 2), default)).Value!;

        var mercearia = report.Rows[0];
        Assert.Equal("Mercearia", mercearia.Name);
        Assert.Equal(120, mercearia.RealCost);
        Assert.Equal(100, mercearia.NetCost);
        Assert.Equal(4.80m, mercearia.FinancialCost);
        Assert.Equal(60, mercearia.AverageDaysInStock);
        Assert.Equal(150, mercearia.SaleValue);
        Assert.Equal(50, mercearia.PotentialProfit);
        Assert.Equal(5, report.Total.QuantityWithoutCost);
        Assert.Equal(5, report.Total.QuantityWithoutPrice);
        Assert.Equal(50, report.Total.PotentialProfit);
    }

    [Fact]
    public async Task Estoque_SemTaxa_NaoDeveInformarCustoFinanceiro()
    {
        _repository.ListStockPositionsAsync(default, default, default).ReturnsForAnyArgs([]);

        var report = (await new InventoryReportHandler(_repository, _categories)
            .Handle(new InventoryReportQuery(InventoryGroupBy.Product, null, null, null), default)).Value!;

        Assert.Null(report.Total.FinancialCost);
        Assert.Equal(0, report.Total.AverageDaysInStock);
    }
}
