using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Users;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Options.SaveOptions;

public sealed class SaveOptionsHandler : IRequestHandler<SaveOptionsCommand, Result<OptionsResponse>>
{
    private readonly ISystemOptionsRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<SaveOptionsHandler> _logger;

    public SaveOptionsHandler(ISystemOptionsRepository repository, ICompanyRepository companyRepository,
        IUnitOfWork unitOfWork, ILogger<SaveOptionsHandler> logger)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<OptionsResponse>> Handle(SaveOptionsCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Gravando as opções da empresa {CompanyId}", command.CompanyId);

        if (command.CompanyId is int companyId)
        {
            var company = await _companyRepository.ValidateCompanyAsync(companyId, ct);

            if (company.IsFailure)
                return Fail(company);
        }

        var (general, store) = await _repository.FindAsync(command.CompanyId, ct);
        var row = command.CompanyId is null ? general : store;

        if (row is null)
        {
            row = new SystemOptions(command.CompanyId);
            _repository.Add(row);
        }

        row.Set(command.AskOpeningCash, command.CountCashOnClose, command.CheckGoods);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        return Result<OptionsResponse>.Ok(command.CompanyId is null
            ? OptionsResponse.From(row, null, null)
            : OptionsResponse.From(general, row, command.CompanyId));
    }

    private Result<OptionsResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao gravar as opções: {Error}", result.Error);
        return Result<OptionsResponse>.Fail(result.Error, result.ErrorType);
    }
}
