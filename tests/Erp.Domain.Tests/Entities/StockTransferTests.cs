using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;

namespace Erp.Domain.Tests.Entities;

public sealed class StockTransferTests
{
    private static StockTransfer CriarTransfer(StockTransferStatus status = StockTransferStatus.Pending)
    {
        var transfer = StockTransfer.Create(1, 2, 3).Value!;
        transfer.AddItem(1, 5m);

        if (status == StockTransferStatus.Canceled)
            transfer.Cancel();

        if (status is StockTransferStatus.Sent or StockTransferStatus.Received)
            transfer.Send();

        if (status == StockTransferStatus.Received)
            transfer.Receive();

        Assert.Equal(status, transfer.Status);
        return transfer;
    }

    private static void AssertFalhaSemAlterarEstado(StockTransfer transfer, Func<Result> acao, string erro)
    {
        var status = transfer.Status;
        var updatedAt = transfer.UpdatedAt;
        var itens = transfer.Items.Count;

        var result = acao();

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
        Assert.Equal(status, transfer.Status);
        Assert.Equal(updatedAt, transfer.UpdatedAt);
        Assert.Equal(itens, transfer.Items.Count);
    }

    [Fact]
    public void Create_TransferComDadosValidos_DeveIniciarPendenteESemItens()
    {
        var start = DateTime.UtcNow;
        var result = StockTransfer.Create(1, 2, 3);
        var finish = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var transfer = result.Value!;
        Assert.Equal(1, transfer.FromCompanyId);
        Assert.Equal(2, transfer.ToCompanyId);
        Assert.Equal(3, transfer.UserId);
        Assert.Equal(StockTransferStatus.Pending, transfer.Status);
        Assert.InRange(transfer.CreatedAt, start, finish);
        Assert.Null(transfer.UpdatedAt);
        Assert.Empty(transfer.Items);
    }

    [Theory]
    [InlineData(0, 2, 3, "O Id da empresa de origem é obrigatório e não pode ser negativo.")]
    [InlineData(1, -2, 3, "O Id da empresa de destino é obrigatório e não pode ser negativo.")]
    [InlineData(1, 1, 3, "A empresa de origem e a de destino devem ser diferentes.")]
    [InlineData(1, 2, 0, "O Id do usuário é obrigatório e não pode ser negativo.")]
    public void Create_TransferComDadosInvalidos_DeveRetornarError(int from, int to, int userId, string erro)
    {
        var result = StockTransfer.Create(from, to, userId);

        Assert.True(result.IsFailure);
        Assert.Equal(erro, result.Error);
    }

    [Fact]
    public void AddItem_TransferPendente_DeveAdicionarItens()
    {
        var transfer = CriarTransfer();

        var result = transfer.AddItem(2, 1.5m);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, transfer.Items.Count);
        Assert.Contains(transfer.Items, i => i.ProductId == 2 && i.Quantity == 1.5m);
        Assert.NotNull(transfer.UpdatedAt);
    }

    [Fact]
    public void AddItem_ProdutoRepetido_DeveRetornarError()
    {
        var transfer = CriarTransfer();

        AssertFalhaSemAlterarEstado(transfer, () => transfer.AddItem(1, 1m), "Produto já adicionado na transferência.");
    }

    [Fact]
    public void AddItem_QuantidadeInvalida_DeveRetornarError()
    {
        var transfer = CriarTransfer();

        AssertFalhaSemAlterarEstado(transfer, () => transfer.AddItem(2, 0m), "A quantidade não pode ser menor ou igual a 0.");
    }

    [Theory]
    [InlineData(StockTransferStatus.Sent)]
    [InlineData(StockTransferStatus.Received)]
    [InlineData(StockTransferStatus.Canceled)]
    public void AddItem_TransferNaoPendente_DeveRetornarError(StockTransferStatus status)
    {
        var transfer = CriarTransfer(status);

        AssertFalhaSemAlterarEstado(transfer, () => transfer.AddItem(2, 1m), "Só é possível adicionar itens em transferências pendentes.");
    }

    [Fact]
    public void Send_TransferPendenteComItens_DeveFicarEnviada()
    {
        var transfer = CriarTransfer();

        var result = transfer.Send();

        Assert.True(result.IsSuccess);
        Assert.Equal(StockTransferStatus.Sent, transfer.Status);
        Assert.NotNull(transfer.UpdatedAt);
    }

    [Fact]
    public void Send_TransferSemItens_DeveRetornarError()
    {
        var transfer = StockTransfer.Create(1, 2, 3).Value!;

        AssertFalhaSemAlterarEstado(transfer, transfer.Send, "A transferência deve ter pelo menos um item.");
    }

    [Theory]
    [InlineData(StockTransferStatus.Sent)]
    [InlineData(StockTransferStatus.Received)]
    [InlineData(StockTransferStatus.Canceled)]
    public void Send_TransferNaoPendente_DeveRetornarError(StockTransferStatus status)
    {
        var transfer = CriarTransfer(status);

        AssertFalhaSemAlterarEstado(transfer, transfer.Send, "Só é possível enviar transferências pendentes.");
    }

    [Fact]
    public void Receive_TransferEnviada_DeveFicarRecebida()
    {
        var transfer = CriarTransfer(StockTransferStatus.Sent);

        var result = transfer.Receive();

        Assert.True(result.IsSuccess);
        Assert.Equal(StockTransferStatus.Received, transfer.Status);
    }

    [Theory]
    [InlineData(StockTransferStatus.Pending)]
    [InlineData(StockTransferStatus.Received)]
    [InlineData(StockTransferStatus.Canceled)]
    public void Receive_TransferNaoEnviada_DeveRetornarError(StockTransferStatus status)
    {
        var transfer = CriarTransfer(status);

        AssertFalhaSemAlterarEstado(transfer, transfer.Receive, "Só é possível receber transferências enviadas.");
    }

    [Fact]
    public void Cancel_TransferPendente_DeveFicarCancelada()
    {
        var transfer = CriarTransfer();

        var result = transfer.Cancel();

        Assert.True(result.IsSuccess);
        Assert.Equal(StockTransferStatus.Canceled, transfer.Status);
    }

    [Theory]
    [InlineData(StockTransferStatus.Sent)]
    [InlineData(StockTransferStatus.Received)]
    [InlineData(StockTransferStatus.Canceled)]
    public void Cancel_TransferNaoPendente_DeveRetornarError(StockTransferStatus status)
    {
        var transfer = CriarTransfer(status);

        AssertFalhaSemAlterarEstado(transfer, transfer.Cancel, "Só é possível cancelar transferências pendentes.");
    }
}
