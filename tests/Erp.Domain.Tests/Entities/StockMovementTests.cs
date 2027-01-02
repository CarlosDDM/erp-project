using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Tests.Entities;

public sealed class StockMovementTests
{
    [Fact]
    public void Create_StockMovementComDadosValidos_DevePreencherTodosOsCampos()
    {
        var start = DateTime.UtcNow;
        var result = StockMovement.Create(1, 2, 3, StockMovementType.Adjustment, -1.125m, 4, 5, 6, "Perda");
        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var movement = result.Value!;
        Assert.Equal(1, movement.CompanyId);
        Assert.Equal(2, movement.ProductId);
        Assert.Equal(3, movement.UserId);
        Assert.Equal(StockMovementType.Adjustment, movement.Type);
        Assert.Equal(-1.125m, movement.Quantity);
        Assert.Equal(4, movement.OrderId);
        Assert.Equal(5, movement.DevolutionId);
        Assert.Equal(6, movement.TransferId);
        Assert.Equal("Perda", movement.Reason);
        Assert.InRange(movement.CreatedAt, start, finish);
    }

    [Theory]
    [InlineData(StockMovementType.Purchase, 1, null, null, null, null)]
    [InlineData(StockMovementType.Sale, -1, 1, null, null, null)]
    [InlineData(StockMovementType.Devolution, 1, null, 1, null, null)]
    [InlineData(StockMovementType.Adjustment, 1, null, null, null, "Inventário")]
    [InlineData(StockMovementType.Adjustment, -1, null, null, null, "Inventário")]
    [InlineData(StockMovementType.TransferIn, 1, null, null, 1, null)]
    [InlineData(StockMovementType.TransferOut, -1, null, null, 1, null)]
    public void Create_TipoComRegrasAtendidas_DeveCriar(StockMovementType type, int quantity,
        int? orderId, int? devolutionId, int? transferId, string? reason)
    {
        var result = StockMovement.Create(1, 1, 1, type, quantity, orderId, devolutionId, transferId, reason);

        Assert.True(result.IsSuccess, result.Error);
    }

    [Theory]
    [InlineData(StockMovementType.Purchase)]
    [InlineData(StockMovementType.Devolution)]
    [InlineData(StockMovementType.TransferIn)]
    public void Create_EntradaComQuantidadeNegativa_DeveRetornarError(StockMovementType type)
    {
        var result = StockMovement.Create(1, 1, 1, type, -1m, 1, 1, 1);

        Assert.True(result.IsFailure);
        Assert.Equal("A quantidade deve ser positiva para movimentações de entrada.", result.Error);
    }

    [Theory]
    [InlineData(StockMovementType.Sale)]
    [InlineData(StockMovementType.TransferOut)]
    public void Create_SaidaComQuantidadePositiva_DeveRetornarError(StockMovementType type)
    {
        var result = StockMovement.Create(1, 1, 1, type, 1m, 1, 1, 1);

        Assert.True(result.IsFailure);
        Assert.Equal("A quantidade deve ser negativa para movimentações de saída.", result.Error);
    }

    [Theory]
    [InlineData(0, 1, 1, "O Id da empresa é obrigatório e não pode ser negativo.")]
    [InlineData(1, 0, 1, "O Id do produto é obrigatório e não pode ser negativo.")]
    [InlineData(1, 1, -1, "O Id do usuário é obrigatório e não pode ser negativo.")]
    public void Create_IdObrigatorioInvalido_DeveRetornarError(int companyId, int productId, int userId, string erro)
    {
        var result = StockMovement.Create(companyId, productId, userId, StockMovementType.Purchase, 1m);

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
    }

    [Theory]
    [InlineData(0, null, null, "O Id do pedido não pode ser zerado ou negativo.")]
    [InlineData(null, -1, null, "O Id da devolução não pode ser zerado ou negativo.")]
    [InlineData(null, null, 0, "O Id da transferência não pode ser zerado ou negativo.")]
    public void Create_IdOpcionalInvalido_DeveRetornarError(int? orderId, int? devolutionId, int? transferId, string erro)
    {
        var result = StockMovement.Create(1, 1, 1, StockMovementType.Purchase, 1m, orderId, devolutionId, transferId);

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
    }

    [Theory]
    [InlineData(StockMovementType.Sale, -1, "O Id do pedido é obrigatório para vendas.")]
    [InlineData(StockMovementType.Devolution, 1, "O Id da devolução é obrigatório para devoluções.")]
    [InlineData(StockMovementType.TransferIn, 1, "O Id da transferência é obrigatório para transferências.")]
    [InlineData(StockMovementType.TransferOut, -1, "O Id da transferência é obrigatório para transferências.")]
    public void Create_SemReferenciaObrigatoria_DeveRetornarError(StockMovementType type, int quantity, string erro)
    {
        var result = StockMovement.Create(1, 1, 1, type, quantity);

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void Create_TipoInvalido_DeveRetornarError(int type)
    {
        var result = StockMovement.Create(1, 1, 1, (StockMovementType)type, 1m);

        Assert.True(result.IsFailure);
        Assert.Equal($"Tipo de movimentação inválido: {type}", result.Error);
    }

    [Theory]
    [InlineData(0, "A quantidade da movimentação não pode ser zero.")]
    [InlineData(1.0001, "A quantidade deve ter no máximo 3 casas decimais.")]
    public void Create_QuantidadeInvalida_DeveRetornarError(decimal quantity, string erro)
    {
        var result = StockMovement.Create(1, 1, 1, StockMovementType.Purchase, quantity);

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_AjusteSemMotivo_DeveRetornarError(string? reason)
    {
        var result = StockMovement.Create(1, 1, 1, StockMovementType.Adjustment, 1m, reason: reason);

        Assert.True(result.IsFailure);
        Assert.Equal("O motivo é obrigatório para ajustes de estoque.", result.Error);
    }

    [Fact]
    public void Create_MotivoCom500Caracteres_DeveCriar()
    {
        var result = StockMovement.Create(1, 1, 1, StockMovementType.Adjustment, 1m, reason: new string('a', 500));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_MotivoComMaisDe500Caracteres_DeveRetornarError()
    {
        var result = StockMovement.Create(1, 1, 1, StockMovementType.Adjustment, 1m, reason: new string('a', 501));

        Assert.True(result.IsFailure);
        Assert.Equal("O motivo não pode ter mais que 500 caracteres.", result.Error);
    }

    private static SupplierPurchasing Compra() => SupplierPurchasing.Create(1, 1, 1, 1, 2m, 5m).Value!;

    [Fact]
    public void CreateForPurchasing_CompraSemId_DeveLigarAInstancia()
    {
        var purchasing = Compra();

        var result = StockMovement.CreateForPurchasing(1, 1, 1, StockMovementType.Purchase, 2m, purchasing);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Same(purchasing, result.Value!.Purchasing);
        Assert.Null(result.Value.PurchasingId);
    }

    [Fact]
    public void CreateForPurchasing_CompraGravada_DeveUsarSomenteOId()
    {
        var purchasing = Compra();
        typeof(SupplierPurchasing).GetProperty(nameof(SupplierPurchasing.Id))!.SetValue(purchasing, 7);

        var result = StockMovement.CreateForPurchasing(1, 1, 1, StockMovementType.Purchase, 2m, purchasing);

        Assert.Equal(7, result.Value!.PurchasingId);
        Assert.Null(result.Value.Purchasing);
    }

    [Fact]
    public void CreateForPurchasing_SemCompra_DeveRetornarError()
    {
        var result = StockMovement.CreateForPurchasing(1, 1, 1, StockMovementType.Purchase, 2m, null!);

        Assert.True(result.IsFailure);
        Assert.Equal("A compra é obrigatória.", result.Error);
    }
}
