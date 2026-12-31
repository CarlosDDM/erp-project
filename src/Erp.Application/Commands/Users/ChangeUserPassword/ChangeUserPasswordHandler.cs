using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Users.ChangeUserPassword;

public sealed class ChangeUserPasswordHandler : IRequestHandler<ChangeUserPasswordCommand, Result>
{
    private readonly IUserRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<ChangeUserPasswordHandler> _logger;

    public ChangeUserPasswordHandler(
        IUserRepository repository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ILogger<ChangeUserPasswordHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<Result> Handle(ChangeUserPasswordCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Alterando a senha do usuário: {UserId}", command.Id);

        var password = UserRules.ValidatePassword(command.NewPassword);

        if (password.IsFailure)
            return Fail(password);

        var user = await _repository.FindForUpdateAsync(command.Id, ct);

        if (user is null)
            return Fail(Result.Fail("Usuário não encontrado.", ErrorType.NotFound));

        var changed = user.ChangePassword(_passwordHasher.Hash(command.NewPassword));

        if (changed.IsFailure)
            return Fail(changed);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        return saved.IsFailure ? Fail(saved) : saved;
    }

    private Result Fail(Result result)
    {
        _logger.LogWarning("Falha ao alterar senha: {Error}", result.Error);
        return result;
    }
}
