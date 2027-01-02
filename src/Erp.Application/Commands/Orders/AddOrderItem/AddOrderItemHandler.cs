using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Pricing;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Orders.AddOrderItem;

public sealed class AddOrderItemHandler : IRequestHandler<AddOrderItemCommand, Result<OrderResponse>>
{
    private readonly IOrderRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IProductRepository _productRepository;
    private readonly IProductBlockRepository _blockRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AddOrderItemHandler> _logger;

    public AddOrderItemHandler(
        IOrderRepository repository,
        ICompanyRepository companyRepository,
        IProductRepository productRepository,
        IProductBlockRepository blockRepository,
        IUnitOfWork unitOfWork,
        ILogger<AddOrderItemHandler> logger)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _productRepository = productRepository;
        _blockRepository = blockRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<OrderResponse>> Handle(AddOrderItemCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Incluindo item no pedido {OrderId}", command.OrderId);

        var order = await _repository.FindForUpdateAsync(command.OrderId, ct);

        if (order is null)
            return Fail(OrderRules.OrderNotFound(command.OrderId));

        var company = await _companyRepository.FindActiveCompanyAsync(order.CompanyId, ct);

        if (company.IsFailure)
            return Fail(company);

        if (command.Item is { ExpectedQuantity: decimal expected, ProductId: int productId }
            && (order.OrderItems.FirstOrDefault(i => i.ProductId == productId && i.PackagingId == command.Item.PackagingId)
                ?.Packages ?? 0) != expected)
            return Fail(Result.Fail("A quantidade desse item já mudou. Confira a venda antes de ler de novo.",
                ErrorType.Conflict));

        var added = await _productRepository.AddItemsAsync(order, company.Value!, [command.Item], _blockRepository, ct);

        if (added.IsFailure)
            return Fail(added);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        return await _repository.ReadResponseAsync(order.Id, ct);
    }

    private Result<OrderResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao incluir item no pedido: {Error}", result.Error);
        return Result<OrderResponse>.Fail(result.Error, result.ErrorType);
    }
}
