using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Users.DisableUser;

public sealed class DisableUserHandler : IRequestHandler<DisableUserCommand, Result>
{
    private readonly IUserRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<DisableUserHandler> _logger;

    public DisableUserHandler(IUserRepository repository, IUnitOfWork unitOfWork, ILogger<DisableUserHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(DisableUserCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Desabilitando usuário: {UserId}", command.Id);

        var user = await _repository.FindForUpdateAsync(command.Id, ct);

        if (user is null)
            return Fail(Result.Fail("Usuário não encontrado.", ErrorType.NotFound));

        var result = user.Disable();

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
