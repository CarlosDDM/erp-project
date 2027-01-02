using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Orders;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Inputs;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Devolutions.CreateDevolution;

public sealed class CreateDevolutionHandler : IRequestHandler<CreateDevolutionCommand, Result<DevolutionResponse>>
{
    private readonly IDevolutionRepository _repository;
    private readonly IOrderRepository _orderRepository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreateDevolutionHandler> _logger;

    public CreateDevolutionHandler(
        IDevolutionRepository repository,
        IOrderRepository orderRepository,
        ICompanyRepository companyRepository,
        IProductRepository productRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ILogger<CreateDevolutionHandler> logger)
    {
        _repository = repository;
        _orderRepository = orderRepository;
        _companyRepository = companyRepository;
        _productRepository = productRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<DevolutionResponse>> Handle(CreateDevolutionCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Registrando devolução do pedido {OrderId} na empresa {CompanyId}",
            command.OrderId, command.CompanyId);

        var order = await _orderRepository.FindForUpdateAsync(command.OrderId, ct);

        if (order is null)
            return Fail(OrderRules.OrderNotFound(command.OrderId));

        var items = (command.Items ?? [])
            .Select(i => i is null ? null! : new DevolutionLineInput(i.OrderItemId, i.Quantity, i.ReturnToStock))
            .ToList();

        var created = order.AddDevolution(command.CompanyId, command.UserId, command.Reason, items);

        if (created.IsFailure)
            return Fail(created);

        var devolution = created.Value!;

        var company = await _companyRepository.ValidateCompanyAsync(command.CompanyId, ct);

        if (company.IsFailure)
            return Fail(company);

        var user = await _userRepository.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        var lines = order.OrderItems.ToDictionary(i => i.Id);
        var productIds = devolution.DevolutionItems.Select(i => lines[i.OrderItemId].ProductId).ToList();

        // Um produto excluído depois da venda ainda pode ser devolvido.
        var products = (await _productRepository.ListByIdsIncludingDeletedAsync(productIds, ct))
            .ToDictionary(p => p.Id);

        foreach (var item in devolution.DevolutionItems)
        {
            var productId = lines[item.OrderItemId].ProductId;

            if (!products.TryGetValue(productId, out var product))
                return Fail(OrderRules.ProductNotFound(productId));

            var quantity = product.ValidateQuantity(item.Quantity);

            if (quantity.IsFailure)
                return Fail(quantity);
        }

        // A devolução entra pelo pedido rastreado; uma única gravação leva os dois.
        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Devolução registrada com sucesso. Id: {DevolutionId}", devolution.Id);

        return await _repository.ReadResponseAsync(devolution.Id, ct);
    }

    private Result<DevolutionResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao registrar devolução: {Error}", result.Error);
        return Result<DevolutionResponse>.Fail(result.Error, result.ErrorType);
    }
}
