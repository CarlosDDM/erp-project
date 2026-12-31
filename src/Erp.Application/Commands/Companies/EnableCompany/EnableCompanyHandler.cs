using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Companies.EnableCompany;

public sealed class EnableCompanyHandler : IRequestHandler<EnableCompanyCommand, Result>
{
    private readonly ICompanyRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<EnableCompanyHandler> _logger;

    public EnableCompanyHandler(
        ICompanyRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<EnableCompanyHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(EnableCompanyCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Habilitando empresa: {CompanyId}", command.Id);

        var company = await _repository.FindForUpdateAsync(command.Id, ct);

        if (company is null)
            return Fail(Result.Fail("Empresa não encontrada.", ErrorType.NotFound));

        var result = company.EnableCompany();

        if (result.IsFailure)
            return Fail(result);

        var parent = await _repository.ValidateParentAsync(company.Type, company.ParentCompanyId, ct);

        if (parent.IsFailure)
            return Fail(parent);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        return saved.IsFailure ? Fail(saved) : saved;
    }

    private Result Fail(Result result)
    {
        _logger.LogWarning("Falha: {Error}", result.Error);
        return result;
    }
}
