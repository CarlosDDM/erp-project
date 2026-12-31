using Erp.Domain.Entities;

namespace Erp.Domain.Tests.Entities;

public sealed class RoleTests
{
    [Fact]
    public void Create_NomeComEspacos_DeveAparar()
    {
        var result = Role.Create("  Caixa ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Caixa", result.Value!.Type);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    public void Create_TamanhoNoLimite_DeveRetornarSucesso(int tamanho)
    {
        Assert.True(Role.Create(new string('a', tamanho)).IsSuccess);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public void Create_NomeInvalido_DeveRetornarErro(string? tipo)
    {
        var result = Role.Create(tipo!);

        Assert.True(result.IsFailure);
        Assert.Equal("O nome do perfil deve ter entre 1 e 30 caracteres.", result.Error);
    }

    [Fact]
    public void Update_NomeValido_DeveAlterar()
    {
        var role = Role.Create("Caixa").Value!;

        Assert.True(role.Update(" Gerente ").IsSuccess);
        Assert.Equal("Gerente", role.Type);
    }

    [Fact]
    public void Update_NomeInvalido_NaoDeveAlterar()
    {
        var role = Role.Create("Caixa").Value!;

        Assert.True(role.Update(" ").IsFailure);
        Assert.Equal("Caixa", role.Type);
    }
}
