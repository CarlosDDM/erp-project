using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.CashSessions.SupplyCashSession;

public sealed class SupplyCashSessionHandler : IRequestHandler<SupplyCashSessionCommand, Result<CashSessionResponse>>
{
    private readonly ICashSessionRepository _repository;
    private readonly IUserRepository _userRepository;
    private readonly ISystemOptionsRepository _options;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<SupplyCashSessionHandler> _logger;

    public SupplyCashSessionHandler(
        ICashSessionRepository repository,
        IUserRepository userRepository,
        ISystemOptionsRepository options,
        IUnitOfWork unitOfWork,
        ILogger<SupplyCashSessionHandler> logger)
    {
        _repository = repository;
        _userRepository = userRepository;
        _options = options;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<CashSessionResponse>> Handle(SupplyCashSessionCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Registrando suprimento no caixa {CashSessionId}", command.CashSessionId);

        // A sessão é carregada antes dos totais: uma venda gravada no intervalo faz a gravação falhar com conflito.
        var found = command.CashSessionId == 0
            ? await _repository.FindOrOpenAsync(_options, command.UserId, command.CompanyId ?? 0, ct)
            : await _repository.FindForUpdateAsync(command.CashSessionId, ct) is { } existing
                ? Result<CashSession>.Ok(existing)
                : Result<CashSession>.Fail(CashSessionRules.CashSessionNotFound(command.CashSessionId).Error,
                    ErrorType.NotFound);

        if (found.IsFailure)
            return Fail(found);

        var session = found.Value!;

        var unchanged = session.EnsureMovements(command.ExpectedMovements);

        if (unchanged.IsFailure)
            return Fail(unchanged);

        var user = await _userRepository.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        var supplied = session.Supply(command.UserId, command.Amount, command.Reason);

        if (supplied.IsFailure)
            return Fail(supplied);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Suprimento registrado com sucesso. Id: {CashSessionId}", session.Id);

        return await _repository.ReadResponseAsync(session.Id, ct);
    }

    private Result<CashSessionResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao registrar suprimento: {Error}", result.Error);
        return Result<CashSessionResponse>.Fail(result.Error, result.ErrorType);
    }
}
