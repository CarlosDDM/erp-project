using Erp.Domain.Common;
using Erp.Domain.Entities;

namespace Erp.Domain.Tests.Entities;

public sealed class UserTests
{
    private static User CriarUser() => User.Create("Carlos", "carlos", "hash").Value!;

    private static void AssertFalhaSemAlterarEstado(User user, Func<Result> acao, string erro)
    {
        var updatedAt = user.UpdatedAt;
        var vinculos = user.UserCompanies.ToList();

        var result = acao();

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
        Assert.Equal(updatedAt, user.UpdatedAt);
        Assert.Equal(vinculos, user.UserCompanies);
    }

    [Fact]
    public void Create_DadosValidos_DevePersistirCampos()
    {
        var start = DateTime.UtcNow;
        var result = User.Create("Carlos", "  Carlos.Daniel  ", "hash");
        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var user = result.Value!;
        Assert.Equal("Carlos", user.Name);
        Assert.Equal("carlos.daniel", user.Login);
        Assert.Equal("hash", user.HashedPassword);
        Assert.InRange(user.CreatedAt, start, finish);
        Assert.Null(user.UpdatedAt);
        Assert.Empty(user.UserCompanies);
    }

    [Fact]
    public void Create_CamposNoTamanhoMaximo_DeveRetornarSucesso()
    {
        var result = User.Create(new string('a', 60), " " + new string('a', 60) + " ", new string('a', 255));

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public void Create_NomeInvalido_DeveRetornarError(string? nome)
    {
        var result = User.Create(nome!, "login", "hash");

        Assert.True(result.IsFailure);
        Assert.Equal("O nome deve ter entre 1 e 60 caracteres.", result.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public void Create_LoginVazioOuMuitoGrande_DeveRetornarError(string? login)
    {
        var result = User.Create("Carlos", login!, "hash");

        Assert.True(result.IsFailure);
        Assert.Equal("O login deve ter entre 1 e 60 caracteres.", result.Error);
    }

    [Theory]
    [InlineData("car los")]
    [InlineData("car\tlos")]
    public void Create_LoginComEspacoInterno_DeveRetornarError(string login)
    {
        var result = User.Create("Carlos", login, "hash");

        Assert.True(result.IsFailure);
        Assert.Equal("O login não pode conter espaços.", result.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_SenhaVazia_DeveRetornarError(string? senha)
    {
        var result = User.Create("Carlos", "carlos", senha!);

        Assert.True(result.IsFailure);
        Assert.Equal("A senha é obrigatória e não pode ter mais de 255 caracteres.", result.Error);
    }

    [Fact]
    public void Create_SenhaMuitoGrande_DeveRetornarError()
    {
        var result = User.Create("Carlos", "carlos", new string('a', 256));

        Assert.True(result.IsFailure);
        Assert.Equal("A senha é obrigatória e não pode ter mais de 255 caracteres.", result.Error);
    }

    [Fact]
    public void AddCompany_UserSemId_DeveAdicionarVinculosComPerfilPorEmpresa()
    {
        var user = CriarUser();

        Assert.True(user.AddCompany(1, 2).IsSuccess);
        Assert.True(user.AddCompany(3, 4).IsSuccess);

        Assert.Equal(2, user.UserCompanies.Count);
        Assert.Contains(user.UserCompanies, uc => uc.CompanyId == 1 && uc.RoleId == 2);
        Assert.Contains(user.UserCompanies, uc => uc.CompanyId == 3 && uc.RoleId == 4);
        Assert.NotNull(user.UpdatedAt);
    }

    [Fact]
    public void AddCompany_EmpresaRepetida_DeveRetornarError()
    {
        var user = CriarUser();
        user.AddCompany(1, 2);

        AssertFalhaSemAlterarEstado(user, () => user.AddCompany(1, 3), "Usuário já vinculado a esta empresa.");
    }

    [Theory]
    [InlineData(0, 1, "O Id da empresa é obrigatório e não pode ser negativo.")]
    [InlineData(-1, 1, "O Id da empresa é obrigatório e não pode ser negativo.")]
    [InlineData(1, 0, "O Id do perfil é obrigatório e não pode ser negativo.")]
    [InlineData(1, -1, "O Id do perfil é obrigatório e não pode ser negativo.")]
    public void AddCompany_IdInvalido_DeveRetornarError(int companyId, int roleId, string erro)
    {
        var user = CriarUser();

        AssertFalhaSemAlterarEstado(user, () => user.AddCompany(companyId, roleId), erro);
    }

    [Fact]
    public void RemoveCompany_ComMaisDeUmVinculo_DeveRemover()
    {
        var user = CriarUser();
        user.AddCompany(1, 2);
        user.AddCompany(3, 4);

        var result = user.RemoveCompany(1);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, Assert.Single(user.UserCompanies).CompanyId);
    }

    [Fact]
    public void RemoveCompany_EmpresaNaoVinculada_DeveRetornarError()
    {
        var user = CriarUser();
        user.AddCompany(1, 2);

        AssertFalhaSemAlterarEstado(user, () => user.RemoveCompany(9), "Usuário não está vinculado a esta empresa.");
    }

    [Fact]
    public void RemoveCompany_UltimoVinculo_DeveRetornarError()
    {
        var user = CriarUser();
        user.AddCompany(1, 2);

        AssertFalhaSemAlterarEstado(user, () => user.RemoveCompany(1), "O usuário deve estar vinculado a pelo menos uma empresa.");
    }

    [Fact]
    public void Update_DadosValidos_DeveNormalizarLogin()
    {
        var user = CriarUser();

        var result = user.Update("Daniel", "  Daniel.C ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Daniel", user.Name);
        Assert.Equal("daniel.c", user.Login);
        Assert.NotNull(user.UpdatedAt);
    }

    [Theory]
    [InlineData("", "login", "O nome deve ter entre 1 e 60 caracteres.")]
    [InlineData("Daniel", " ", "O login deve ter entre 1 e 60 caracteres.")]
    [InlineData("Daniel", "da niel", "O login não pode conter espaços.")]
    public void Update_DadosInvalidos_NaoDeveAlterar(string name, string login, string erro)
    {
        var user = CriarUser();

        AssertFalhaSemAlterarEstado(user, () => user.Update(name, login), erro);
        Assert.Equal("Carlos", user.Name);
        Assert.Equal("carlos", user.Login);
    }

    [Fact]
    public void ChangePassword_HashValido_DeveTrocar()
    {
        var user = CriarUser();

        Assert.True(user.ChangePassword("novo").IsSuccess);
        Assert.Equal("novo", user.HashedPassword);
        Assert.NotNull(user.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void ChangePassword_HashVazio_NaoDeveAlterar(string? hash)
    {
        var user = CriarUser();

        AssertFalhaSemAlterarEstado(user, () => user.ChangePassword(hash!), "A senha é obrigatória e não pode ter mais de 255 caracteres.");
        Assert.Equal("hash", user.HashedPassword);
    }

    [Fact]
    public void DisableEnable_DeveAlternarEImpedirRepeticao()
    {
        var user = CriarUser();
        Assert.False(user.IsDisabled);

        AssertFalhaSemAlterarEstado(user, user.Enable, "O usuário já está ativo.");
        Assert.True(user.Disable().IsSuccess);
        Assert.True(user.IsDisabled);
        AssertFalhaSemAlterarEstado(user, user.Disable, "O usuário já está inativo.");
        Assert.True(user.Enable().IsSuccess);
        Assert.False(user.IsDisabled);
    }

    [Fact]
    public void ChangeRole_VinculoExistente_DeveTrocarPerfil()
    {
        var user = CriarUser();
        user.AddCompany(1, 2);

        var result = user.ChangeRole(1, 5);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, Assert.Single(user.UserCompanies).RoleId);
    }

    [Fact]
    public void ChangeRole_SemVinculo_DeveRetornarNotFound()
    {
        var user = CriarUser();
        user.AddCompany(1, 2);

        AssertFalhaSemAlterarEstado(user, () => user.ChangeRole(9, 5), "Usuário não está vinculado a esta empresa.");
        Assert.Equal(ErrorType.NotFound, user.ChangeRole(9, 5).ErrorType);
    }

    [Fact]
    public void ChangeRole_PerfilInvalido_NaoDeveAlterar()
    {
        var user = CriarUser();
        user.AddCompany(1, 2);

        AssertFalhaSemAlterarEstado(user, () => user.ChangeRole(1, 0), "O Id do perfil é obrigatório e não pode ser negativo.");
        Assert.Equal(2, Assert.Single(user.UserCompanies).RoleId);
    }
}
