using Erp.Infra.Data.Security;

namespace Erp.Infra.Data.Tests.Security;

public sealed class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void Hash_Senha_DeveGerarFormatoVersionadoQueCabeNaColuna()
    {
        var hash = _hasher.Hash("senha-secreta");
        var parts = hash.Split('$');

        Assert.True(hash.Length <= 255);
        Assert.Equal(["pbkdf2-sha256", "v1", "600000"], parts[..3]);
        Assert.Equal(16, Convert.FromBase64String(parts[3]).Length);
        Assert.Equal(32, Convert.FromBase64String(parts[4]).Length);
        Assert.DoesNotContain("senha-secreta", hash);
    }

    [Fact]
    public void Hash_MesmaSenha_DeveUsarSaltDiferente()
    {
        Assert.NotEqual(_hasher.Hash("senha-secreta"), _hasher.Hash("senha-secreta"));
    }

    [Fact]
    public void Verify_SenhaCorretaEIncorreta_DeveDistinguir()
    {
        var hash = _hasher.Hash("senha-secreta");

        Assert.True(_hasher.Verify("senha-secreta", hash));
        Assert.False(_hasher.Verify("Senha-secreta", hash));
        Assert.False(_hasher.Verify("", hash));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("texto-qualquer")]
    [InlineData("pbkdf2-sha256$v1$600000$abc$def")]
    [InlineData("pbkdf2-sha256$v2$1$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("outro$v1$1$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("pbkdf2-sha256$v1$0$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("pbkdf2-sha256$v1$-1$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("pbkdf2-sha256$v1$2000000000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("pbkdf2-sha256$v1$1$AAAA$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("pbkdf2-sha256$v1$1$AAAAAAAAAAAAAAAAAAAAAA==$")]
    public void Verify_HashMalformado_DeveRetornarFalse(string? hash)
    {
        Assert.False(_hasher.Verify("senha-secreta", hash!));
    }
}
