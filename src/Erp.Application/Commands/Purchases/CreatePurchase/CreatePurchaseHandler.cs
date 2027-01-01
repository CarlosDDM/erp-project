using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Suppliers;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Purchases.CreatePurchase;

public sealed class CreatePurchaseHandler : IRequestHandler<CreatePurchaseCommand, Result<CreatedPurchaseResponse>>
{
    private readonly ISupplierPurchasingRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly ISupplierRepository _supplierRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUserRepository _userRepository;
    private readonly IStockLedger _stockLedger;
    private readonly IProductBlockRepository _blockRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreatePurchaseHandler> _logger;

    public CreatePurchaseHandler(
        ISupplierPurchasingRepository repository,
        ICompanyRepository companyRepository,
        ISupplierRepository supplierRepository,
        IProductRepository productRepository,
        IUserRepository userRepository,
        IStockLedger stockLedger,
        IProductBlockRepository blockRepository,
        IUnitOfWork unitOfWork,
        ILogger<CreatePurchaseHandler> logger)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _supplierRepository = supplierRepository;
        _productRepository = productRepository;
        _userRepository = userRepository;
        _stockLedger = stockLedger;
        _blockRepository = blockRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<CreatedPurchaseResponse>> Handle(CreatePurchaseCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Registrando compra do fornecedor {SupplierId} para a empresa {CompanyId}",
            command.SupplierId, command.CompanyId);

        if (command.Items is null || command.Items.Count == 0)
            return Fail(Result.Fail("A compra deve ter pelo menos um item."));

        var purchases = new List<SupplierPurchasing>(command.Items.Count);
        var productIds = new HashSet<int>();

        foreach (var item in command.Items)
        {
            var created = SupplierPurchasing.Create(command.CompanyId, command.SupplierId, item.ProductId, command.UserId,
                item.Quantity, item.UnitPrice, item.Discount, item.Freight, item.AddedTaxes, item.RecoverableTaxes);

            if (created.IsFailure)
                return Fail(created);

            if (!productIds.Add(item.ProductId))
                return Fail(Result.Fail($"O produto {item.ProductId} está repetido na compra."));

            purchases.Add(created.Value!);
        }

        var company = await _companyRepository.ValidateCompanyAsync(command.CompanyId, ct);

        if (company.IsFailure)
            return Fail(company);

        var supplier = await _supplierRepository.ValidateActiveSupplierAsync(command.SupplierId, ct);

        if (supplier.IsFailure)
            return Fail(supplier);

        var user = await _userRepository.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        var products = (await _productRepository.ListByIdsAsync(productIds, ct)).ToDictionary(p => p.Id);

        foreach (var purchase in purchases)
        {
            if (!products.TryGetValue(purchase.ProductId, out var product))
                return Fail(Result.Fail($"Produto {purchase.ProductId} não encontrado.", ErrorType.NotFound));

            var quantity = product.ValidateQuantity(purchase.Quantity);

            if (quantity.IsFailure)
                return Fail(quantity);
        }

        var allowed = await _blockRepository.ValidateStockEntryAllowedAsync(command.CompanyId, productIds, ct);

        if (allowed.IsFailure)
            return Fail(allowed);

        foreach (var purchase in purchases)
            _repository.Add(purchase);

        var changes = purchases
            .Select(p => new StockChange(p.CompanyId, p.ProductId, p.UserId, StockMovementType.Purchase, p.Quantity)
            {
                Purchasing = p,
                Cost = p.UnitCost
            })
            .ToList();

        var applied = await _stockLedger.ApplyAsync(changes, ct);

        if (applied.IsFailure)
            return Fail(applied);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        var ids = purchases.Select(p => p.Id).ToList();

        _logger.LogInformation("Compra registrada com sucesso. Ids: {PurchasingIds}", ids);

        var details = await _repository.ListDetailsByIdsAsync(ids, ct);

        return Result<CreatedPurchaseResponse>.Ok(new CreatedPurchaseResponse(
            details.Select(PurchaseResponse.From).ToList(),
            purchases.Sum(p => p.Total)));
    }

    private Result<CreatedPurchaseResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao registrar compra: {Error}", result.Error);
        return Result<CreatedPurchaseResponse>.Fail(result.Error, result.ErrorType);
    }
}
