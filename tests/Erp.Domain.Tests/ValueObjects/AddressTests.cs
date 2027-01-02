using Erp.Domain.Common;
using Erp.Domain.ValueObjects;

namespace Erp.Domain.Tests.ValueObjects;

public sealed class AddressTests
{
    private static Result<Address> Criar(
        string? street = "Rua A",
        string? number = "10",
        string? complement = "Sala 1",
        string? district = "Centro",
        string? city = "São Paulo",
        string? cityIbgeCode = "3550308",
        string? state = "SP",
        string? zipCode = "01001000")
        => Address.Create(street!, number!, complement, district!, city!, cityIbgeCode!, state!, zipCode!);

    private static void AssertFalha(Result<Address> result, string erro)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
        Assert.Null(result.Value);
    }

    [Fact]
    public void Create_DadosValidos_DevePersistirCampos()
    {
        var result = Criar();

        Assert.True(result.IsSuccess);

        var address = result.Value!;
        Assert.Equal("Rua A", address.Street);
        Assert.Equal("10", address.Number);
        Assert.Equal("Sala 1", address.Complement);
        Assert.Equal("Centro", address.District);
        Assert.Equal("São Paulo", address.City);
        Assert.Equal("3550308", address.CityIbgeCode);
        Assert.Equal("SP", address.State);
        Assert.Equal("01001000", address.ZipCode);
    }

    [Fact]
    public void Create_MesmosValores_DevemSerIguais()
    {
        Assert.Equal(Criar().Value, Criar().Value);
    }

    [Fact]
    public void Create_SemComplemento_DeveRetornarSucesso()
    {
        var result = Criar(complement: null);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value!.Complement);
    }

    [Fact]
    public void Create_CamposNoTamanhoMaximo_DeveRetornarSucesso()
    {
        var result = Criar(new string('a', 150), new string('1', 20), new string('a', 100), new string('a', 100), new string('a', 100));

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("")]
    public void Create_CamposObrigatoriosVazios_DeveRetornarError(string? valor)
    {
        AssertFalha(Criar(street: valor), "O logradouro deve ter entre 1 e 150 caracteres.");
        AssertFalha(Criar(number: valor), "O número deve ter entre 1 e 20 caracteres.");
        AssertFalha(Criar(district: valor), "O bairro deve ter entre 1 e 100 caracteres.");
        AssertFalha(Criar(city: valor), "A cidade deve ter entre 1 e 100 caracteres.");
    }

    [Fact]
    public void Create_CamposAcimaDoTamanhoMaximo_DeveRetornarError()
    {
        AssertFalha(Criar(street: new string('a', 151)), "O logradouro deve ter entre 1 e 150 caracteres.");
        AssertFalha(Criar(number: new string('1', 21)), "O número deve ter entre 1 e 20 caracteres.");
        AssertFalha(Criar(complement: new string('a', 101)), "O complemento deve ter entre 1 e 100 caracteres.");
        AssertFalha(Criar(district: new string('a', 101)), "O bairro deve ter entre 1 e 100 caracteres.");
        AssertFalha(Criar(city: new string('a', 101)), "A cidade deve ter entre 1 e 100 caracteres.");
    }

    [Fact]
    public void Create_ComplementoEmBranco_DeveRetornarError()
    {
        AssertFalha(Criar(complement: " "), "O complemento deve ter entre 1 e 100 caracteres.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("355030")]
    [InlineData("35503080")]
    [InlineData("355030a")]
    [InlineData("٣٥٥٠٣٠٨")]
    public void Create_CodigoIbgeInvalido_DeveRetornarError(string? codigo)
    {
        AssertFalha(Criar(cityIbgeCode: codigo), "O código IBGE da cidade deve ter 7 dígitos.");
    }

    [Theory]
    [InlineData("AC")] [InlineData("AL")] [InlineData("AP")] [InlineData("AM")] [InlineData("BA")]
    [InlineData("CE")] [InlineData("DF")] [InlineData("ES")] [InlineData("GO")] [InlineData("MA")]
    [InlineData("MT")] [InlineData("MS")] [InlineData("MG")] [InlineData("PA")] [InlineData("PB")]
    [InlineData("PR")] [InlineData("PE")] [InlineData("PI")] [InlineData("RJ")] [InlineData("RN")]
    [InlineData("RS")] [InlineData("RO")] [InlineData("RR")] [InlineData("SC")] [InlineData("SP")]
    [InlineData("SE")] [InlineData("TO")]
    public void Create_UfValidaEmMinusculo_DeveNormalizar(string uf)
    {
        var result = Criar(state: uf.ToLowerInvariant());

        Assert.True(result.IsSuccess);
        Assert.Equal(uf, result.Value!.State);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("XX")]
    [InlineData("SPA")]
    public void Create_UfInvalida_DeveRetornarError(string? uf)
    {
        AssertFalha(Criar(state: uf), "UF inválida.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0100100")]
    [InlineData("010010000")]
    [InlineData("01001-00")]
    public void Create_CepInvalido_DeveRetornarError(string? cep)
    {
        AssertFalha(Criar(zipCode: cep), "O CEP deve ter 8 dígitos.");
    }
}
