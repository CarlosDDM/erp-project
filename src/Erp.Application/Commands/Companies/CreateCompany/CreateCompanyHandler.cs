using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Application.Rules;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Companies.CreateCompany;

public sealed class CreateCompanyHandler : IRequestHandler<CreateCompanyCommand, Result<CompanyResponse>>
{
    private readonly ICompanyRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBrazilianUtils _brazilianUtils;
    private readonly ILogger<CreateCompanyHandler> _logger;

    public CreateCompanyHandler(
        ICompanyRepository repository,
        IUnitOfWork unitOfWork,
        IBrazilianUtils brazilianUtils,
        ILogger<CreateCompanyHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _brazilianUtils = brazilianUtils;
        _logger = logger;
    }

    public async Task<Result<CompanyResponse>> Handle(CreateCompanyCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Criando empresa: {CompanyName}", command.Name);

        var cnpj = _brazilianUtils.ParseCnpj(command.Cnpj);

        if (cnpj.IsFailure)
            return Fail(cnpj);

        var created = Company.Create(command.Name, command.Type, cnpj.Value, command.ParentCompanyId);

        if (created.IsFailure)
            return Fail(created);

        var parent = await _repository.ValidateParentAsync(command.Type, command.ParentCompanyId, ct);

        if (parent.IsFailure)
            return Fail(parent);

        var available = await _repository.ValidateCnpjAvailableAsync(cnpj.Value, null, ct);

        if (available.IsFailure)
            return Fail(available);

        var company = created.Value!;
        _repository.Add(company);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Empresa criada com sucesso. Id: {CompanyId}", company.Id);

        return Result<CompanyResponse>.Ok(CompanyResponse.From(company));
    }

    private Result<CompanyResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao criar empresa: {Error}", result.Error);
        return Result<CompanyResponse>.Fail(result.Error, result.ErrorType);
    }
}
