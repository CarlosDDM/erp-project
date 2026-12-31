using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Roles.CreateRole;

public sealed class CreateRoleHandler : IRequestHandler<CreateRoleCommand, Result<RoleResponse>>
{
    private readonly IRoleRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreateRoleHandler> _logger;

    public CreateRoleHandler(IRoleRepository repository, IUnitOfWork unitOfWork, ILogger<CreateRoleHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<RoleResponse>> Handle(CreateRoleCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Criando perfil: {RoleType}", command.Type);

        var created = Role.Create(command.Type);

        if (created.IsFailure)
            return Fail(created);

        var role = created.Value!;
        var available = await _repository.ValidateTypeAvailableAsync(role.Type, null, ct);

        if (available.IsFailure)
            return Fail(available);

        _repository.Add(role);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Perfil criado com sucesso. Id: {RoleId}", role.Id);

        return Result<RoleResponse>.Ok(RoleResponse.From(role));
    }

    private Result<RoleResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao criar perfil: {Error}", result.Error);
        return Result<RoleResponse>.Fail(result.Error, result.ErrorType);
    }
}
