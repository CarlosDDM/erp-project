using Erp.Application.Services;

namespace Erp.Application.Tests.Services;

public sealed class BrazilianUtilsServiceTests
{
    private readonly BrazilianUtilsService _service = new();

    [Theory]
    [InlineData("11222333000181")]
    [InlineData("11.222.333/0001-81")]
    [InlineData("  11.222.333/0001-81  ")]
    public void Cnpj_NumericoValido_DeveRetornarTrue(string cnpj)
    {
        Assert.True(_service.Cnpj(cnpj));
    }

    [Theory]
    [InlineData("12ABC34501DE35")]
    [InlineData("12.ABC.345/01DE-35")]
    [InlineData("12.abc.345/01de-35")]
    public void Cnpj_AlfanumericoValido_DeveRetornarTrue(string cnpj)
    {
        Assert.True(_service.Cnpj(cnpj));
    }

    [Theory]
    [InlineData("11222333000182")]
    [InlineData("11222333000191")]
    [InlineData("12ABC34501DE36")]
    [InlineData("12ABC34501DF35")]
    public void Cnpj_DigitoVerificadorInvalido_DeveRetornarFalse(string cnpj)
    {
        Assert.False(_service.Cnpj(cnpj));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("1122233300018")]
    [InlineData("112223330001811")]
    public void Cnpj_VazioOuTamanhoInvalido_DeveRetornarFalse(string cnpj)
    {
        Assert.False(_service.Cnpj(cnpj));
    }

    [Theory]
    [InlineData("00000000000000")]
    [InlineData("11111111111111")]
    [InlineData("AAAAAAAAAAAAAA")]
    public void Cnpj_TodosCaracteresIguais_DeveRetornarFalse(string cnpj)
    {
        Assert.False(_service.Cnpj(cnpj));
    }

    [Theory]
    [InlineData("12ABC34501DE3A")]
    [InlineData("12ABC34501DEA5")]
    [InlineData("12ABC345@1DE35")]
    [InlineData("12ÁBC34501DE35")]
    [InlineData("12ABC 34501DE35")]
    public void Cnpj_CaracteresInvalidos_DeveRetornarFalse(string cnpj)
    {
        Assert.False(_service.Cnpj(cnpj));
    }

    [Theory]
    [InlineData(" 12.abc.345/01de-35 ", "12ABC34501DE35")]
    [InlineData("11 222 333 0001 81", "11222333000181")]
    public void NormalizeCnpj_ComMascaraEEspacos_DeveRetornarSomenteCaracteres(string cnpj, string esperado)
    {
        Assert.Equal(esperado, _service.NormalizeCnpj(cnpj));
    }
}
