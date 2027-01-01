using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using OrderEntity = Erp.Domain.Entities.Order;

namespace Erp.Application.Commands.Orders.CreateOrder;

public sealed class CreateOrderHandler : IRequestHandler<CreateOrderCommand, Result<OrderResponse>>
{
    private readonly IOrderRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUserRepository _userRepository;
    private readonly IProductBlockRepository _blockRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreateOrderHandler> _logger;

    public CreateOrderHandler(
        IOrderRepository repository,
        ICompanyRepository companyRepository,
        IProductRepository productRepository,
        IUserRepository userRepository,
        IProductBlockRepository blockRepository,
        IUnitOfWork unitOfWork,
        ILogger<CreateOrderHandler> logger)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _productRepository = productRepository;
        _userRepository = userRepository;
        _blockRepository = blockRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<OrderResponse>> Handle(CreateOrderCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Criando pedido para a empresa {CompanyId} pelo usuário {UserId}",
            command.CompanyId, command.UserId);

        var created = OrderEntity.Create(command.CompanyId, command.UserId);

        if (created.IsFailure)
            return Fail(created);

        var order = created.Value!;

        var company = await _companyRepository.FindActiveCompanyAsync(command.CompanyId, ct);

        if (company.IsFailure)
            return Fail(company);

        var user = await _userRepository.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        if (command.Items is { Count: > 0 })
        {
            var added = await _productRepository.AddItemsAsync(order, company.Value!, command.Items, _blockRepository, ct);

            if (added.IsFailure)
                return Fail(added);
        }

        _repository.Add(order);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Pedido criado com sucesso. Id: {OrderId}", order.Id);

        return await _repository.ReadResponseAsync(order.Id, ct);
    }

    private Result<OrderResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao criar pedido: {Error}", result.Error);
        return Result<OrderResponse>.Fail(result.Error, result.ErrorType);
    }
}
