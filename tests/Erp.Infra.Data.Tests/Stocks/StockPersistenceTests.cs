using Microsoft.EntityFrameworkCore;
using Erp.Domain.Entities;
using Erp.Domain.ValueObjects;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Repositories;

namespace Erp.Infra.Data.Tests.Stocks;

public sealed class StockPersistenceTests
{
    // Porta inválida: qualquer acesso ao banco faria o teste falhar.
    private static ErpDbContext Contexto() => new(new DbContextOptionsBuilder<ErpDbContext>()
        .UseNpgsql("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x")
        .Options);

    [Fact]
    public async Task FindForUpdate_SaldoRecemAdicionado_DeveReaproveitarSemConsultar()
    {
        using var context = Contexto();
        var repository = new StockRepository(context);
        var stock = Stock.Create(1, 2, 0).Value!;
        repository.Add(stock);

        var found = await repository.FindForUpdateAsync([new StockKey(1, 2)]);

        Assert.Same(stock, Assert.Single(found));
    }

    [Theory]
    [InlineData(typeof(Stock))]
    [InlineData(typeof(StockTransfer))]
    [InlineData(typeof(Order))]
    [InlineData(typeof(Devolution))]
    public void Modelo_EntidadeConcorrente_DeveUsarXminComoToken(Type type)
    {
        using var context = Contexto();

        var version = context.Model.FindEntityType(type)!.FindProperty("Version")!;

        Assert.True(version.IsConcurrencyToken);
        Assert.Equal("xmin", version.GetColumnName());
    }
}
