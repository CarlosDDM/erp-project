using Microsoft.EntityFrameworkCore;
using Erp.Infra.Data.Context;

namespace Erp.Infra.Data.Tests;

public sealed class EnumStorageTests
{
    [Fact]
    public void Modelo_TodoEnum_DeveSerGravadoPeloNome()
    {
        using var context = new ErpDbContext(new DbContextOptionsBuilder<ErpDbContext>()
            .UseNpgsql("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x")
            .Options);

        var enums = context.Model.GetEntityTypes()
            .SelectMany(e => e.GetProperties())
            .Where(p => (Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType).IsEnum)
            .ToList();

        var numericos = enums
            .Where(p => !p.GetColumnType().StartsWith("character varying"))
            .Select(p => $"{p.DeclaringType.DisplayName()}.{p.Name}");

        Assert.NotEmpty(enums);
        Assert.Empty(numericos);
    }

    [Fact]
    public void Modelo_TodoEnum_DeveCaberNaColuna()
    {
        using var context = new ErpDbContext(new DbContextOptionsBuilder<ErpDbContext>()
            .UseNpgsql("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x")
            .Options);

        var maiores = context.Model.GetEntityTypes()
            .SelectMany(e => e.GetProperties())
            .Select(p => (Property: p, Type: Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType))
            .Where(p => p.Type.IsEnum && Enum.GetNames(p.Type).Max(n => n.Length) > p.Property.GetMaxLength())
            .Select(p => $"{p.Property.DeclaringType.DisplayName()}.{p.Property.Name}");

        Assert.Empty(maiores);
    }
}
