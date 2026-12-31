using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Users.AddUserCompany;

public sealed class AddUserCompanyHandler : IRequestHandler<AddUserCompanyCommand, Result<UserResponse>>
{
    private readonly IUserRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AddUserCompanyHandler> _logger;

    public AddUserCompanyHandler(
        IUserRepository repository,
        ICompanyRepository companyRepository,
        IRoleRepository roleRepository,
        IUnitOfWork unitOfWork,
        ILogger<AddUserCompanyHandler> logger)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<UserResponse>> Handle(AddUserCompanyCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Vinculando usuário {UserId} à empresa {CompanyId}", command.UserId, command.CompanyId);

        var user = await _repository.FindForUpdateAsync(command.UserId, ct);

        if (user is null)
            return Fail(Result.Fail("Usuário não encontrado.", ErrorType.NotFound));

        var added = user.AddCompany(command.CompanyId, command.RoleId);

        if (added.IsFailure)
            return Fail(added);

        var company = await _companyRepository.ValidateCompanyAsync(command.CompanyId, ct);

        if (company.IsFailure)
            return Fail(company);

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
        _logger.LogWarning("Falha ao vincular usuário à empresa: {Error}", result.Error);
        return Result<UserResponse>.Fail(result.Error, result.ErrorType);
    }
}
