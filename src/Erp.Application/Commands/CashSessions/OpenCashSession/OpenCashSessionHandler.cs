using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.CashSessions.OpenCashSession;

public sealed class OpenCashSessionHandler : IRequestHandler<OpenCashSessionCommand, Result<CashSessionResponse>>
{
    private readonly ICashSessionRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IUserRepository _userRepository;
    private readonly ISystemOptionsRepository _options;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<OpenCashSessionHandler> _logger;

    public OpenCashSessionHandler(
        ICashSessionRepository repository,
        ICompanyRepository companyRepository,
        IUserRepository userRepository,
        ISystemOptionsRepository options,
        IUnitOfWork unitOfWork,
        ILogger<OpenCashSessionHandler> logger)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _userRepository = userRepository;
        _options = options;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<CashSessionResponse>> Handle(OpenCashSessionCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Abrindo o caixa do usuário {UserId} na empresa {CompanyId}", command.UserId,
            command.CompanyId);

        var session = CashSession.Open(command.CompanyId, command.UserId, command.OpeningAmount);

        if (session.IsFailure)
            return Fail(session);

        var company = await _companyRepository.ValidateCompanyAsync(command.CompanyId, ct);

        if (company.IsFailure)
            return Fail(company);

        var user = await _userRepository.ValidateActiveUserAsync(command.UserId, ct);

        if (user.IsFailure)
            return Fail(user);

        if (await _repository.FindOpenIdAsync(command.UserId, ct) is not null)
            return Fail(Result.Fail($"O usuário {command.UserId} já possui um caixa aberto.", ErrorType.Conflict));

        var rules = await _options.ReadCashRulesAsync(command.CompanyId, ct);
        session = CashSession.Open(command.CompanyId, command.UserId, command.OpeningAmount, rules.CountCashOnClose);

        _repository.Add(session.Value!);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Caixa aberto com sucesso. Id: {CashSessionId}", session.Value!.Id);

        return await _repository.ReadResponseAsync(session.Value!.Id, ct);
    }

    private Result<CashSessionResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao abrir caixa: {Error}", result.Error);
        return Result<CashSessionResponse>.Fail(result.Error, result.ErrorType);
    }
}
