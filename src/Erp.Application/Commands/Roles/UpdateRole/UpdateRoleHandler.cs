using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Roles.UpdateRole;

public sealed class UpdateRoleHandler : IRequestHandler<UpdateRoleCommand, Result<RoleResponse>>
{
    private readonly IRoleRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UpdateRoleHandler> _logger;

    public UpdateRoleHandler(IRoleRepository repository, IUnitOfWork unitOfWork, ILogger<UpdateRoleHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<RoleResponse>> Handle(UpdateRoleCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Atualizando perfil: {RoleId}", command.Id);

        var role = await _repository.FindForUpdateAsync(command.Id, ct);

        if (role is null)
            return Fail(Result.Fail("Perfil não encontrado.", ErrorType.NotFound));

        var updated = role.Update(command.Type);

        if (updated.IsFailure)
            return Fail(updated);

        var available = await _repository.ValidateTypeAvailableAsync(role.Type, command.Id, ct);

        if (available.IsFailure)
            return Fail(available);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        return Result<RoleResponse>.Ok(RoleResponse.From(role));
    }

    private Result<RoleResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao atualizar perfil: {Error}", result.Error);
        return Result<RoleResponse>.Fail(result.Error, result.ErrorType);
    }
}
