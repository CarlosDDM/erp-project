using Erp.Domain.Entities;

namespace Erp.Domain.Tests.Entities;

public sealed class SupplierTests
{
    private const string Cnpj = "11222333000181";
    private const string Telefone = "11988887777";
    private const string Email = "contato@fornecedor.com.br";

    private static Supplier Novo() => Supplier.Create("Fornecedor", Cnpj, Telefone, Email).Value!;

    [Fact]
    public void Create_DadosValidos_DeveNormalizarEHabilitar()
    {
        var result = Supplier.Create("  Fornecedor  ", "12ABC34501DE35", "(11) 98888-7777", "  Contato@Fornecedor.COM ");

        Assert.True(result.IsSuccess);
        var supplier = result.Value!;
        Assert.Equal("Fornecedor", supplier.Name);
        Assert.Equal("12ABC34501DE35", supplier.Cnpj);
        Assert.Equal("11988887777", supplier.Phone);
        Assert.Equal("contato@fornecedor.com", supplier.Email);
        Assert.False(supplier.IsDisabled);
        Assert.NotEqual(default, supplier.CreatedAt);
        Assert.Null(supplier.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_NomeVazio_DeveFalhar(string? name)
        => Assert.True(Supplier.Create(name!, Cnpj, Telefone, Email).IsFailure);

    [Theory]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void Create_TamanhoDoNome_DeveRespeitarLimite(int length, bool valido)
        => Assert.Equal(valido, Supplier.Create(new string('a', length), Cnpj, Telefone, Email).IsSuccess);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1122233300018")]
    [InlineData("112223330001811")]
    [InlineData("11.222.333/000")]
    [InlineData("12abc34501de35")]
    public void Create_CnpjNaoNormalizadoOuComTamanhoErrado_DeveFalhar(string? cnpj)
        => Assert.True(Supplier.Create("Fornecedor", cnpj!, Telefone, Email).IsFailure);

    [Theory]
    [InlineData("1133334444", "1133334444")]
    [InlineData("(11) 3333-4444", "1133334444")]
    [InlineData("+55 (11) 98888-7777", "11988887777")]
    [InlineData("+551133334444", "1133334444")]
    [InlineData("55 99999-8888", "55999998888")]
    public void Create_TelefoneValido_DeveNormalizar(string phone, string esperado)
    {
        var result = Supplier.Create("Fornecedor", Cnpj, phone, Email);

        Assert.True(result.IsSuccess);
        Assert.Equal(esperado, result.Value!.Phone);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("988887777")]
    [InlineData("119888877771")]
    [InlineData("11.98888.7777")]
    [InlineData("11 9888a-7777")]
    [InlineData("+1 11988887777")]
    [InlineData("+55 988887777")]
    public void Create_TelefoneInvalido_DeveFalhar(string? phone)
        => Assert.True(Supplier.Create("Fornecedor", Cnpj, phone!, Email).IsFailure);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("contato")]
    [InlineData("contato@")]
    [InlineData("@fornecedor.com")]
    [InlineData("contato@fornecedor")]
    [InlineData("contato@fornecedor..com")]
    [InlineData("contato@.com")]
    [InlineData("con tato@fornecedor.com")]
    [InlineData("a@b@fornecedor.com")]
    public void Create_EmailInvalido_DeveFalhar(string? email)
        => Assert.True(Supplier.Create("Fornecedor", Cnpj, Telefone, email!).IsFailure);

    [Theory]
    [InlineData(150, true)]
    [InlineData(151, false)]
    public void Create_TamanhoDoEmail_DeveRespeitarLimite(int length, bool valido)
    {
        var email = new string('a', length - "@b.com".Length) + "@b.com";

        Assert.Equal(valido, Supplier.Create("Fornecedor", Cnpj, Telefone, email).IsSuccess);
    }

    [Fact]
    public void Update_DadosValidos_DeveAlterarENormalizar()
    {
        var supplier = Novo();

        var result = supplier.Update("Outro", "12ABC34501DE35", "(11) 3333-4444", "NOVO@x.com");

        Assert.True(result.IsSuccess);
        Assert.Equal("Outro", supplier.Name);
        Assert.Equal("12ABC34501DE35", supplier.Cnpj);
        Assert.Equal("1133334444", supplier.Phone);
        Assert.Equal("novo@x.com", supplier.Email);
        Assert.NotNull(supplier.UpdatedAt);
    }

    [Fact]
    public void Update_DadoInvalido_NaoDeveAlterarNada()
    {
        var supplier = Novo();

        var result = supplier.Update("Outro", "12ABC34501DE35", "1133334444", "invalido");

        Assert.True(result.IsFailure);
        Assert.Equal("Fornecedor", supplier.Name);
        Assert.Equal(Cnpj, supplier.Cnpj);
        Assert.Equal(Telefone, supplier.Phone);
        Assert.Null(supplier.UpdatedAt);
    }

    [Fact]
    public void Disable_Habilitado_DeveDesabilitar()
    {
        var supplier = Novo();

        Assert.True(supplier.Disable().IsSuccess);
        Assert.True(supplier.IsDisabled);
        Assert.NotNull(supplier.UpdatedAt);
    }

    [Fact]
    public void Disable_JaDesabilitado_DeveFalhar()
    {
        var supplier = Novo();
        supplier.Disable();

        Assert.True(supplier.Disable().IsFailure);
    }

    [Fact]
    public void Enable_Desabilitado_DeveHabilitar()
    {
        var supplier = Novo();
        supplier.Disable();

        Assert.True(supplier.Enable().IsSuccess);
        Assert.False(supplier.IsDisabled);
    }

    [Fact]
    public void Enable_JaHabilitado_DeveFalhar()
        => Assert.True(Novo().Enable().IsFailure);
}
