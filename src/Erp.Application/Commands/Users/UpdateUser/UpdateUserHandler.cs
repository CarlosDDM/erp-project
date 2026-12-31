using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Users.UpdateUser;

public sealed class UpdateUserHandler : IRequestHandler<UpdateUserCommand, Result<UserResponse>>
{
    private readonly IUserRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UpdateUserHandler> _logger;

    public UpdateUserHandler(IUserRepository repository, IUnitOfWork unitOfWork, ILogger<UpdateUserHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<UserResponse>> Handle(UpdateUserCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Atualizando usuário: {UserId}", command.Id);

        var user = await _repository.FindForUpdateAsync(command.Id, ct);

        if (user is null)
            return Fail(Result.Fail("Usuário não encontrado.", ErrorType.NotFound));

        var updated = user.Update(command.Name, command.Login);

        if (updated.IsFailure)
            return Fail(updated);

        var available = await _repository.ValidateLoginAvailableAsync(user.Login, command.Id, ct);

        if (available.IsFailure)
            return Fail(available);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        var links = await _repository.ListLinksAsync([user.Id], ct);

        return Result<UserResponse>.Ok(UserResponse.From(user, links));
    }

    private Result<UserResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao atualizar usuário: {Error}", result.Error);
        return Result<UserResponse>.Fail(result.Error, result.ErrorType);
    }
}
