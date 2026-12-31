using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Users.ChangeUserCompanyRole;

public sealed class ChangeUserCompanyRoleHandler : IRequestHandler<ChangeUserCompanyRoleCommand, Result<UserResponse>>
{
    private readonly IUserRepository _repository;
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ChangeUserCompanyRoleHandler> _logger;

    public ChangeUserCompanyRoleHandler(
        IUserRepository repository,
        IRoleRepository roleRepository,
        IUnitOfWork unitOfWork,
        ILogger<ChangeUserCompanyRoleHandler> logger)
    {
        _repository = repository;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<UserResponse>> Handle(ChangeUserCompanyRoleCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Alterando o perfil do usuário {UserId} na empresa {CompanyId}", command.UserId, command.CompanyId);

        var user = await _repository.FindForUpdateAsync(command.UserId, ct);

        if (user is null)
            return Fail(Result.Fail("Usuário não encontrado.", ErrorType.NotFound));

        var changed = user.ChangeRole(command.CompanyId, command.RoleId);

        if (changed.IsFailure)
            return Fail(changed);

        var role = await _roleRepository.ValidateRoleAsync(command.RoleId, ct);

        if (role.IsFailure)
            return Fail(role);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        var links = await _repository.ListLinksAsync([user.Id], ct);

        return Result<UserResponse>.Ok(UserResponse.From(user, links));
    }

    private Result<UserResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao alterar perfil do vínculo: {Error}", result.Error);
        return Result<UserResponse>.Fail(result.Error, result.ErrorType);
    }
}
