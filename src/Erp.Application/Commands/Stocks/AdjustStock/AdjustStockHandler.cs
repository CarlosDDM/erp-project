using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Application.Rules;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Commands.Stocks.AdjustStock;

public sealed class AdjustStockHandler : IRequestHandler<AdjustStockCommand, Result<StockBalanceResponse>>
{
    private readonly ICompanyRepository _companyRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUserRepository _userRepository;
    private readonly IStockLedger _ledger;
    private readonly IProductBlockRepository _blockRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AdjustStockHandler> _logger;

    public AdjustStockHandler(
        ICompanyRepository companyRepository,
        IProductRepository productRepository,
        IUserRepository userRepository,
        IStockLedger ledger,
        IProductBlockRepository blockRepository,
        IUnitOfWork unitOfWork,
        ILogger<AdjustStockHandler> logger)
    {
        _companyRepository = companyRepository;
        _productRepository = productRepository;
        _userRepository = userRepository;
        _ledger = ledger;
        _blockRepository = blockRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<StockBalanceResponse>> Handle(AdjustStockCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Ajustando estoque. Empresa: {CompanyId}, Produto: {ProductId}, Quantidade: {Quantity}",
            command.CompanyId, command.ProductId, command.Quantity);

        var company = await _companyRepository.ValidateCompanyAsync(command.CompanyId, ct);

        if (company.IsFailure)
            return Fail(company);

        var user = await _userRepository.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        var product = (await _productRepository.ListByIdsAsync([command.ProductId], ct)).FirstOrDefault();

        if (product is null)
            return Fail(Result.Fail($"Produto {command.ProductId} não encontrado.", ErrorType.NotFound));

        var quantity = product.ValidateQuantity(command.Quantity);

        if (quantity.IsFailure)
            return Fail(quantity);

        // A saída continua permitida: é por ela que se dá baixa em perda.
        if (command.Quantity > 0)
        {
            var allowed = await _blockRepository.ValidateStockEntryAllowedAsync(command.CompanyId, [command.ProductId], ct);

            if (allowed.IsFailure)
                return Fail(allowed);
        }

        var applied = await _ledger.ApplyAsync(
            new StockChange(command.CompanyId, command.ProductId, command.UserId, StockMovementType.Adjustment, command.Quantity)
            {
                Reason = command.Reason,
                Cost = command.UnitCost is decimal cost ? new StockCost(cost, cost) : null
            }, ct);

        if (applied.IsFailure)
            return Fail(applied);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Estoque ajustado. Novo saldo: {Balance}", applied.Value!.Quantity);

        return Result<StockBalanceResponse>.Ok(StockBalanceResponse.From(applied.Value!));
    }

    private Result<StockBalanceResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao ajustar estoque: {Error}", result.Error);
        return Result<StockBalanceResponse>.Fail(result.Error, result.ErrorType);
    }
}
