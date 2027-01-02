using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Commands.Companies.SetCompanyFiscalData;

public sealed class SetCompanyFiscalDataHandler : IRequestHandler<SetCompanyFiscalDataCommand, Result<CompanyResponse>>
{
    private readonly ICompanyRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<SetCompanyFiscalDataHandler> _logger;

    public SetCompanyFiscalDataHandler(
        ICompanyRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<SetCompanyFiscalDataHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<CompanyResponse>> Handle(SetCompanyFiscalDataCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Definindo dados fiscais da empresa: {CompanyId}", command.Id);

        var company = await _repository.FindForUpdateAsync(command.Id, ct);

        if (company is null)
            return Fail(Result.Fail("Empresa não encontrada.", ErrorType.NotFound));

        var input = command.Address;

        var address = Address.Create(input.Street, input.Number, input.Complement, input.District,
            input.City, input.CityIbgeCode, input.State, input.ZipCode);

        if (address.IsFailure)
            return Fail(address);

        var result = company.SetFiscalData(command.LegalName, command.StateRegistration, command.TaxRegime, address.Value!);

        if (result.IsFailure)
            return Fail(result);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Dados fiscais atualizados. Id: {CompanyId}", company.Id);

        return Result<CompanyResponse>.Ok(CompanyResponse.From(company));
    }

    private Result<CompanyResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao definir dados fiscais: {Error}", result.Error);
        return Result<CompanyResponse>.Fail(result.Error, result.ErrorType);
    }
}
