using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.ReadModels;

namespace Erp.Domain.Interfaces;

public interface IOrderRepository
{
    void Add(Order order);

    /// <summary>Devolve o pedido rastreado, com itens, pagamentos e devoluções.</summary>
    Task<Order?> FindForUpdateAsync(int id, CancellationToken ct = default);

    /// <summary>Considera também produtos excluídos.</summary>
    Task<OrderDetail?> FindDetailAsync(int id, CancellationToken ct = default);

    /// <summary>Do mais recente para o mais antigo; as datas devem estar em UTC.</summary>
    Task<PagedResult<OrderSummary>> ListAllAsync(int pageNumber, int pageSize, int? companyId = null, int? userId = null,
        OrderStatus? status = null, DateTime? from = null, DateTime? to = null, OrderPaymentMethod? paymentMethod = null,
        CancellationToken ct = default);

    /// <summary>Soma das vendas pagas entre as que passam pelos mesmos filtros.</summary>
    Task<decimal> SumApprovedAsync(int? companyId = null, int? userId = null, OrderStatus? status = null,
        DateTime? from = null, DateTime? to = null, OrderPaymentMethod? paymentMethod = null, CancellationToken ct = default);

    /// <summary>Marca o pedido recebido de uma venda cancelada na loja; gravar com IUnitOfWork.</summary>
    Task MarkInboundCanceledAsync(int inboundOrderId, CancellationToken ct = default);
}
