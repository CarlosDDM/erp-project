using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.CashSessions;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Application.Queries.Pricing;
using Erp.Application.Rules;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Orders.CheckoutOrder;

public sealed class CheckoutOrderHandler : IRequestHandler<CheckoutOrderCommand, Result<OrderResponse>>
{
    private readonly IOrderRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICashSessionRepository _cashSessionRepository;
    private readonly IStockLedger _stockLedger;
    private readonly IProductBlockRepository _blockRepository;
    private readonly ISystemOptionsRepository _options;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CheckoutOrderHandler> _logger;

    public CheckoutOrderHandler(
        IOrderRepository repository,
        ICompanyRepository companyRepository,
        IProductRepository productRepository,
        IUserRepository userRepository,
        ICashSessionRepository cashSessionRepository,
        IStockLedger stockLedger,
        IProductBlockRepository blockRepository,
        ISystemOptionsRepository options,
        IUnitOfWork unitOfWork,
        ILogger<CheckoutOrderHandler> logger)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _productRepository = productRepository;
        _userRepository = userRepository;
        _cashSessionRepository = cashSessionRepository;
        _stockLedger = stockLedger;
        _blockRepository = blockRepository;
        _options = options;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<OrderResponse>> Handle(CheckoutOrderCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Finalizando o pedido {OrderId}", command.OrderId);

        var order = await _repository.FindForUpdateAsync(command.OrderId, ct);

        if (order is null)
            return Fail(OrderRules.OrderNotFound(command.OrderId));

        if (order.Status == OrderStatus.Pending && command.ExpectedTotal is decimal total && total != order.Amount)
            return Fail(Result.Fail("O total da venda mudou. Confira os itens antes de receber.", ErrorType.Conflict));

        var payments = (command.Payments ?? [])
            .Select(p => p is null ? null! : new PaymentInput(p.Method, p.Amount))
            .ToList();

        var checkout = order.Checkout(payments);

        if (checkout.IsFailure)
            return Fail(checkout);

        var company = await _companyRepository.FindActiveCompanyAsync(order.CompanyId, ct);

        if (company.IsFailure)
            return Fail(company);

        var user = await _userRepository.ValidateActiveUserAsync(order.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        // Um produto pode ter sido excluído ou mudado de tipo depois de entrar no pedido.
        var products = (await _productRepository.ListByIdsAsync(order.OrderItems.Select(i => i.ProductId).ToList(), ct))
            .ToDictionary(p => p.Id);

        foreach (var item in order.OrderItems)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
                return Fail(OrderRules.ProductNotFound(item.ProductId));

            var quantity = product.ValidateQuantity(item.Quantity);

            if (quantity.IsFailure)
                return Fail(quantity);
        }

        // O múltiplo vale para a soma do produto, avulso e em embalagens. Só aqui: tirar itens nunca trava a venda.
        foreach (var line in order.OrderItems.GroupBy(i => i.ProductId))
        {
            var multiple = products[line.Key].ValidateSaleMultiple(line.Sum(i => i.Quantity));

            if (multiple.IsFailure)
                return Fail(multiple);
        }

        // O bloqueio pode ter entrado com a venda já aberta, como num recolhimento.
        var allowed = await _blockRepository.ValidateSaleAllowedAsync(order.CompanyId, products.Keys, ct);

        if (allowed.IsFailure)
            return Fail(allowed);

        var session = await _cashSessionRepository.FindOrOpenAsync(_options, order.UserId, order.CompanyId, ct);

        if (session.IsFailure)
            return Fail(session);

        var registered = session.Value!.RegisterSale(order);

        if (registered.IsFailure)
            return Fail(registered);

        var sold = await _stockLedger.SellStockAsync(order, ct);

        if (sold.IsFailure)
            return Fail(sold);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Pedido finalizado com sucesso. Id: {OrderId}", order.Id);

        return await _repository.ReadResponseAsync(order.Id, ct);
    }

    private Result<OrderResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao finalizar pedido: {Error}", result.Error);
        return Result<OrderResponse>.Fail(result.Error, result.ErrorType);
    }
}
