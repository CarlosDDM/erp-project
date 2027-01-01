using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Tests.Entities;

public sealed class ProductBlockTests
{
    private static ProductBlock Bloqueio(int? companyId = null, string? reason = "Lote")
        => ProductBlock.Create(1, ProductBlockType.Sale, companyId, reason, 7).Value!;

    [Fact]
    public void Create_DadosValidos_DeveGuardarQuemQuandoEOMotivoSemEspacos()
    {
        var block = Bloqueio(3, "  Recolhimento  ");

        Assert.Equal(1, block.ProductId);
        Assert.Equal(3, block.CompanyId);
        Assert.Equal(ProductBlockType.Sale, block.Type);
        Assert.Equal("Recolhimento", block.Reason);
        Assert.Equal(7, block.UserId);
        Assert.NotEqual(default, block.CreatedAt);
    }

    [Fact]
    public void Create_MotivoEmBranco_DeveFicarSemMotivo() => Assert.Null(Bloqueio(reason: "   ").Reason);

    [Theory]
    [InlineData(0, 1, null, 1, 0)]
    [InlineData(1, 9, null, 1, 0)]
    [InlineData(1, 1, 0, 1, 0)]
    [InlineData(1, 1, null, 0, 0)]
    [InlineData(1, 1, null, 1, 201)]
    public void Create_DadosInvalidos_DeveFalhar(int productId, int type, int? companyId, int userId, int reasonLength)
        => Assert.True(ProductBlock
            .Create(productId, (ProductBlockType)type, companyId, new string('a', reasonLength), userId)
            .IsFailure);

    [Fact]
    public void AppliesTo_ComLoja_DeveValerSoParaEla()
    {
        Assert.True(Bloqueio(2).AppliesTo(2));
        Assert.False(Bloqueio(2).AppliesTo(1));
    }

    [Fact]
    public void AppliesTo_SemLoja_DeveValerParaQualquerUma() => Assert.True(Bloqueio().AppliesTo(999));

    [Fact]
    public void ChangeReason_MesmoMotivo_DevePreservarQuemEQuando()
    {
        var block = Bloqueio();
        var when = block.CreatedAt;

        Assert.True(block.ChangeReason(" Lote ", 8).IsSuccess);
        Assert.Equal(7, block.UserId);
        Assert.Equal(when, block.CreatedAt);
    }

    [Fact]
    public void ChangeReason_OutroMotivo_DeveRegistrarQuemMudou()
    {
        var block = Bloqueio();

        Assert.True(block.ChangeReason("Validade", 8).IsSuccess);
        Assert.Equal("Validade", block.Reason);
        Assert.Equal(8, block.UserId);
    }

    [Fact]
    public void ChangeReason_LongoDemais_DeveFalharSemMudar()
    {
        var block = Bloqueio();

        Assert.True(block.ChangeReason(new string('a', 201), 8).IsFailure);
        Assert.Equal("Lote", block.Reason);
    }
}
