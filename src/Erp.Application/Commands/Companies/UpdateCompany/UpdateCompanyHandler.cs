using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Application.Rules;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Companies.UpdateCompany;

public sealed class UpdateCompanyHandler : IRequestHandler<UpdateCompanyCommand, Result<CompanyResponse>>
{
    private readonly ICompanyRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBrazilianUtils _brazilianUtils;
    private readonly ILogger<UpdateCompanyHandler> _logger;

    public UpdateCompanyHandler(
        ICompanyRepository repository,
        IUnitOfWork unitOfWork,
        IBrazilianUtils brazilianUtils,
        ILogger<UpdateCompanyHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _brazilianUtils = brazilianUtils;
        _logger = logger;
    }

    public async Task<Result<CompanyResponse>> Handle(UpdateCompanyCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Atualizando empresa: {CompanyId}", command.Id);

        var company = await _repository.FindForUpdateAsync(command.Id, ct);

        if (company is null)
            return Fail(Result.Fail("Empresa não encontrada.", ErrorType.NotFound));

        var cnpj = _brazilianUtils.ParseCnpj(command.Cnpj);

        if (cnpj.IsFailure)
            return Fail(cnpj);

        var becomesBranch = company.Type == CompanyType.Matriz && command.Type == CompanyType.Filial;

        // As regras do domínio rodam antes das consultas; nada é gravado se uma verificação posterior falhar.
        var updated = company.Update(command.Name, command.Type, cnpj.Value, command.ParentCompanyId);

        if (updated.IsFailure)
            return Fail(updated);

        if (becomesBranch && await _repository.HasBranchesAsync(command.Id, ct))
            return Fail(Result.Fail("Uma matriz com filiais não pode ser transformada em filial.", ErrorType.Conflict));

        var parent = await _repository.ValidateParentAsync(command.Type, command.ParentCompanyId, ct);

        if (parent.IsFailure)
            return Fail(parent);

        var available = await _repository.ValidateCnpjAvailableAsync(cnpj.Value, command.Id, ct);

        if (available.IsFailure)
            return Fail(available);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Empresa atualizada com sucesso. Id: {CompanyId}", company.Id);

        return Result<CompanyResponse>.Ok(CompanyResponse.From(company));
    }

    private Result<CompanyResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao atualizar empresa: {Error}", result.Error);
        return Result<CompanyResponse>.Fail(result.Error, result.ErrorType);
    }
}
