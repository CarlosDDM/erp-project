using Erp.Domain.Entities;

namespace Erp.Domain.Tests.Entities;

public sealed class DevolutionTests
{
    [Fact]
    public void Create_DevolutionComDadosValidos_DeveCriarDevolutionERetornar()
    {
        var start = DateTime.UtcNow;
        var result = Devolution.Create(1, 2, 3, "Produto com defeito");
        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var devolution = result.Value!;
        Assert.Equal(1, devolution.OrderId);
        Assert.Equal(2, devolution.CompanyId);
        Assert.Equal(3, devolution.UserId);
        Assert.Equal("Produto com defeito", devolution.Reason);
        Assert.InRange(devolution.CreatedAt, start, finish);
        Assert.Null(devolution.UpdatedAt);
    }

    [Fact]
    public void Create_DevolutionSemReason_DeveCriarDevolution()
    {
        var result = Devolution.Create(1, 2, 3);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value!.Reason);
    }

    [Fact]
    public void Create_DevolutionComReasonDe500Caracteres_DeveCriarDevolution()
    {
        var result = Devolution.Create(1, 2, 3, new string('a', 500));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_DevolutionComReasonAcimaDe500Caracteres_DeveRetornarError()
    {
        var result = Devolution.Create(1, 2, 3, new string('a', 501));

        Assert.True(result.IsFailure);
        Assert.Equal("O motivo deve ter no máximo 500 caracteres.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_DevolutionComOrderIdInvalido_DeveRetornarError(int orderId)
    {
        var result = Devolution.Create(orderId, 2, 3);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id do pedido é obrigatório e não pode ser negativo.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_DevolutionComCompanyIdInvalido_DeveRetornarError(int companyId)
    {
        var result = Devolution.Create(1, companyId, 3);

        Assert.True(result.IsFailure);
        Assert.Equal("O Id da empresa não pode ser zerado ou negativo.", result.Error);
    }
}
