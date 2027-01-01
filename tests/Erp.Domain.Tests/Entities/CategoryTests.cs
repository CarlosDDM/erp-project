using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Tests.Entities;

public sealed class CategoryTests
{
    private static readonly Category Departamento = Category.Create("Mercearia").Value!;
    private static readonly Category Secao = Category.Create("Bebidas", Departamento).Value!;
    private static readonly Category Categoria = Category.Create("Refrigerantes", Secao).Value!;

    [Fact]
    public void Create_DeveDefinirONivelPeloPai()
    {
        Assert.Equal(CategoryLevel.Department, Departamento.Level);
        Assert.Equal(CategoryLevel.Section, Secao.Level);
        Assert.Equal(CategoryLevel.Category, Categoria.Level);
    }

    [Fact]
    public void Create_AbaixoDeCategoria_DeveFalhar() => Assert.True(Category.Create("Cola", Categoria).IsFailure);

    [Fact]
    public void Create_DeveRemoverEspacosDoNome() => Assert.Equal("Limpeza", Category.Create("  Limpeza ").Value!.Name);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_NomeVazio_DeveFalhar(string? nome) => Assert.True(Category.Create(nome!).IsFailure);

    [Fact]
    public void Create_NomeLongo_DeveFalhar() => Assert.True(Category.Create(new string('a', 81)).IsFailure);

    [Fact]
    public void Update_PaiDoNivelErrado_DeveFalharSemAlterar()
    {
        var secao = Category.Create("Frios", Departamento).Value!;

        Assert.True(secao.Update("Outra", Secao).IsFailure);
        Assert.True(secao.Update("Outra").IsFailure);
        Assert.Equal("Frios", secao.Name);
        Assert.True(Category.Create("Casa").Value!.Update("Casa", Departamento).IsFailure);
        Assert.True(Category.Create("Sucos", Secao).Value!.Update("Sucos", Departamento).IsFailure);
    }

    [Fact]
    public void Update_PaiCorreto_DeveAlterar()
    {
        var secao = Category.Create("Frios", Departamento).Value!;

        Assert.True(secao.Update("Laticínios", Category.Create("Perecíveis").Value!).IsSuccess);
        Assert.Equal("Laticínios", secao.Name);
        Assert.NotNull(secao.UpdatedAt);
    }
}
