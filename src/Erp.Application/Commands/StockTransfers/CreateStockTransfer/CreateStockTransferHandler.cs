using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Responses;
using Erp.Application.Rules;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.StockTransfers.CreateStockTransfer;

public sealed class CreateStockTransferHandler : IRequestHandler<CreateStockTransferCommand, Result<StockTransferResponse>>
{
    private readonly IStockTransferRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUserRepository _userRepository;
    private readonly IProductBlockRepository _blockRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreateStockTransferHandler> _logger;

    public CreateStockTransferHandler(
        IStockTransferRepository repository,
        ICompanyRepository companyRepository,
        IProductRepository productRepository,
        IUserRepository userRepository,
        IProductBlockRepository blockRepository,
        IUnitOfWork unitOfWork,
        ILogger<CreateStockTransferHandler> logger)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _productRepository = productRepository;
        _userRepository = userRepository;
        _blockRepository = blockRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<StockTransferResponse>> Handle(CreateStockTransferCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Criando transferência da empresa {FromCompanyId} para {ToCompanyId}",
            command.FromCompanyId, command.ToCompanyId);

        var created = StockTransfer.Create(command.FromCompanyId, command.ToCompanyId, command.UserId);

        if (created.IsFailure)
            return Fail(created);

        if (command.Items is null || command.Items.Count == 0)
            return Fail(Result.Fail("A transferência deve ter pelo menos um item."));

        var transfer = created.Value!;

        foreach (var item in command.Items)
        {
            var added = transfer.AddItem(item.ProductId, item.Quantity);

            if (added.IsFailure)
                return Fail(added);
        }

        var origin = await _companyRepository.ValidateCompanyAsync(command.FromCompanyId, ct);

        if (origin.IsFailure)
            return Fail(origin);

        var destination = await _companyRepository.ValidateCompanyAsync(command.ToCompanyId, ct);

        if (destination.IsFailure)
            return Fail(destination);

        var user = await _userRepository.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        var products = (await _productRepository.ListByIdsAsync(transfer.Items.Select(i => i.ProductId).ToList(), ct))
            .ToDictionary(p => p.Id);

        foreach (var item in transfer.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
                return Fail(Result.Fail($"Produto {item.ProductId} não encontrado.", ErrorType.NotFound));

            var quantity = product.ValidateQuantity(item.Quantity);

            if (quantity.IsFailure)
                return Fail(quantity);
        }

        var allowed = await _blockRepository.ValidateTransferAllowedAsync(command.ToCompanyId, products.Keys, ct);

        if (allowed.IsFailure)
            return Fail(allowed);

        _repository.Add(transfer);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Transferência criada com sucesso. Id: {TransferId}", transfer.Id);

        var detail = await _repository.FindDetailAsync(transfer.Id, ct);

        return Result<StockTransferResponse>.Ok(StockTransferResponse.From(detail!));
    }

    private Result<StockTransferResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao criar transferência: {Error}", result.Error);
        return Result<StockTransferResponse>.Fail(result.Error, result.ErrorType);
    }
}
