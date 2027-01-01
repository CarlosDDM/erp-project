using Microsoft.EntityFrameworkCore;
using Erp.Domain.Entities;
using Erp.Infra.Data.Context;

namespace Erp.Infra.Data.Tests.Products;

public sealed class ProductBlockModelTests
{
    private static ErpDbContext Contexto() => new(new DbContextOptionsBuilder<ErpDbContext>()
        .UseNpgsql("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x")
        .Options);

    [Fact]
    public void Modelo_Bloqueio_NaoDeveRepetirPorProdutoTipoELojaNemSemLoja()
    {
        using var context = Contexto();

        var indexes = context.Model.FindEntityType(typeof(ProductBlock))!.GetIndexes()
            .Where(i => i.IsUnique)
            .Select(i => (Columns: string.Join(',', i.Properties.Select(p => p.Name)), Filter: i.GetFilter()))
            .OrderBy(i => i.Columns)
            .ToList();

        // O índice filtrado é o que segura dois "todas as lojas": nele o CompanyId nulo não entra na chave.
        Assert.Equal(
            [("ProductId,Type", "\"CompanyId\" IS NULL"), ("ProductId,Type,CompanyId", null)],
            indexes);
    }

    [Fact]
    public void Modelo_Bloqueio_NaoDeveApagarEmCascata()
    {
        using var context = Contexto();

        var keys = context.Model.FindEntityType(typeof(ProductBlock))!.GetForeignKeys().ToList();

        Assert.Equal(3, keys.Count);
        Assert.All(keys, k => Assert.Equal(DeleteBehavior.NoAction, k.DeleteBehavior));
    }
}
