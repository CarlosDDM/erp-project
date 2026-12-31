using Erp.Domain.Entities;

namespace Erp.Domain.Tests.Entities;

public sealed class UserCompanyTests
{
    [Fact]
    public void Create_DadosValidos_DevePersistirCampos()
    {
        var start = DateTime.UtcNow;
        var result = UserCompany.Create(1, 2, 3);
        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var userCompany = result.Value!;
        Assert.Equal(1, userCompany.UserId);
        Assert.Equal(2, userCompany.CompanyId);
        Assert.Equal(3, userCompany.RoleId);
        Assert.InRange(userCompany.CreatedAt, start, finish);
    }

    [Theory]
    [InlineData(0, 2, 3, "O Id do usuário é obrigatório e não pode ser negativo.")]
    [InlineData(-1, 2, 3, "O Id do usuário é obrigatório e não pode ser negativo.")]
    [InlineData(1, 0, 3, "O Id da empresa é obrigatório e não pode ser negativo.")]
    [InlineData(1, -1, 3, "O Id da empresa é obrigatório e não pode ser negativo.")]
    [InlineData(1, 2, 0, "O Id do perfil é obrigatório e não pode ser negativo.")]
    [InlineData(1, 2, -1, "O Id do perfil é obrigatório e não pode ser negativo.")]
    public void Create_IdInvalido_DeveRetornarError(int userId, int companyId, int roleId, string erro)
    {
        var result = UserCompany.Create(userId, companyId, roleId);

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
        Assert.Null(result.Value);
    }
}
