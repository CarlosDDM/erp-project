using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.CashSessions;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Devolutions.ApproveDevolution;

public sealed class ApproveDevolutionHandler : IRequestHandler<ApproveDevolutionCommand, Result<DevolutionResponse>>
{
    private readonly IDevolutionRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICashSessionRepository _cashSessionRepository;
    private readonly IStockLedger _stockLedger;
    private readonly ISystemOptionsRepository _options;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ApproveDevolutionHandler> _logger;

    public ApproveDevolutionHandler(
        IDevolutionRepository repository,
        ICompanyRepository companyRepository,
        IUserRepository userRepository,
        ICashSessionRepository cashSessionRepository,
        IStockLedger stockLedger,
        ISystemOptionsRepository options,
        IUnitOfWork unitOfWork,
        ILogger<ApproveDevolutionHandler> logger)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _userRepository = userRepository;
        _cashSessionRepository = cashSessionRepository;
        _stockLedger = stockLedger;
        _options = options;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<DevolutionResponse>> Handle(ApproveDevolutionCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Aprovando a devolução {DevolutionId}", command.Id);

        var devolution = await _repository.FindForUpdateAsync(command.Id, ct);

        if (devolution is null)
            return Fail(DevolutionRules.DevolutionNotFound(command.Id));

        var approved = devolution.Approve(command.ItemIds);

        if (approved.IsFailure)
            return Fail(approved);

        var company = await _companyRepository.ValidateCompanyAsync(devolution.CompanyId, ct);

        if (company.IsFailure)
            return Fail(company);

        var user = await _userRepository.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        // Apenas os itens aprovados nesta chamada; os aprovados antes já foram reembolsados.
        var refund = approved.Value!.Sum(i => i.RefundAmount);

        // Na venda de um canal o reembolso pode ter sido feito lá: sem forma informada, nenhum caixa muda.
        var refundedInChannel = command.RefundMethod is null
            && await _repository.IsChannelSaleAsync(devolution.OrderId, ct);

        if (refund > 0 && !refundedInChannel)
        {
            if (command.RefundMethod is not OrderPaymentMethod method)
                return Fail(Result.Fail("Informe a forma de reembolso."));

            var session = await _cashSessionRepository.FindOrOpenAsync(_options, command.UserId, devolution.CompanyId, ct);

            if (session.IsFailure)
                return Fail(session);

            var sales = await _cashSessionRepository.SumSalesAsync(session.Value!.Id, ct);
            var registered = session.Value!.RegisterRefund(command.UserId, devolution, method, refund, sales);

            if (registered.IsFailure)
                return Fail(registered);
        }

        var restock = approved.Value!.Where(i => i.ReturnToStock).ToList();

        if (restock.Count > 0)
        {
            var productIds = await _repository.FindProductIdsAsync(restock.Select(i => i.OrderItemId).ToList(), ct);

            var changes = restock
                .Select(i => new StockChange(devolution.CompanyId, productIds[i.OrderItemId], command.UserId,
                    StockMovementType.Devolution, i.Quantity)
                {
                    Devolution = devolution,
                    Reason = devolution.Reason
                })
                .ToList();

            var applied = await _stockLedger.ApplyAsync(changes, ct);

            if (applied.IsFailure)
                return Fail(applied);
        }

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Devolução aprovada com sucesso. Id: {DevolutionId}", devolution.Id);

        return await _repository.ReadResponseAsync(devolution.Id, ct);
    }

    private Result<DevolutionResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao aprovar devolução: {Error}", result.Error);
        return Result<DevolutionResponse>.Fail(result.Error, result.ErrorType);
    }
}
