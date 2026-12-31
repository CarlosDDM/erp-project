using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Companies.DisableCompany;

public sealed class DisableCompanyHandler : IRequestHandler<DisableCompanyCommand, Result>
{
    private readonly ICompanyRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<DisableCompanyHandler> _logger;

    public DisableCompanyHandler(
        ICompanyRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<DisableCompanyHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(DisableCompanyCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Desabilitando empresa: {CompanyId}", command.Id);

        var company = await _repository.FindForUpdateAsync(command.Id, ct);

        if (company is null)
            return Fail(Result.Fail("Empresa não encontrada.", ErrorType.NotFound));

        var result = company.DisableCompany();

        if (result.IsFailure)
            return Fail(result);

        if (company.Type == CompanyType.Matriz && await _repository.HasActiveBranchesAsync(command.Id, ct))
            return Fail(Result.Fail("A matriz possui filiais ativas e não pode ser desabilitada.", ErrorType.Conflict));

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        return saved.IsFailure ? Fail(saved) : saved;
    }

    private Result Fail(Result result)
    {
        _logger.LogWarning("Falha: {Error}", result.Error);
        return result;
    }
}
