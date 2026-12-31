using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Users.RemoveUserCompany;

public sealed class RemoveUserCompanyHandler : IRequestHandler<RemoveUserCompanyCommand, Result>
{
    private readonly IUserRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RemoveUserCompanyHandler> _logger;

    public RemoveUserCompanyHandler(IUserRepository repository, IUnitOfWork unitOfWork, ILogger<RemoveUserCompanyHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(RemoveUserCompanyCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Removendo vínculo do usuário: {UserId}", command.Id);

        var user = await _repository.FindForUpdateAsync(command.Id, ct);

        if (user is null)
            return Fail(Result.Fail("Usuário não encontrado.", ErrorType.NotFound));

        var result = user.RemoveCompany(command.CompanyId);

        if (result.IsFailure)
            return Fail(result);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        return saved.IsFailure ? Fail(saved) : saved;
    }

    private Result Fail(Result result)
    {
        _logger.LogWarning("Falha: {Error}", result.Error);
        return result;
    }
}
