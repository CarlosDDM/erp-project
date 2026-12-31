using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Users.CreateUser;

public sealed class CreateUserHandler : IRequestHandler<CreateUserCommand, Result<UserResponse>>
{
    private readonly IUserRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<CreateUserHandler> _logger;

    public CreateUserHandler(
        IUserRepository repository,
        ICompanyRepository companyRepository,
        IRoleRepository roleRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ILogger<CreateUserHandler> logger)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<Result<UserResponse>> Handle(CreateUserCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Criando usuário: {Login}", command.Login);

        var password = UserRules.ValidatePassword(command.Password);

        if (password.IsFailure)
            return Fail(password);

        if (command.Companies is null || command.Companies.Count == 0 || command.Companies.Any(c => c is null))
            return Fail(Result.Fail("Informe pelo menos uma empresa para o usuário."));

        var created = User.Create(command.Name, command.Login, _passwordHasher.Hash(command.Password));

        if (created.IsFailure)
            return Fail(created);

        var user = created.Value!;

        foreach (var link in command.Companies)
        {
            var added = user.AddCompany(link.CompanyId, link.RoleId);

            if (added.IsFailure)
                return Fail(added);
        }

        var available = await _repository.ValidateLoginAvailableAsync(user.Login, null, ct);

        if (available.IsFailure)
            return Fail(available);

        foreach (var link in command.Companies)
        {
            var company = await _companyRepository.ValidateCompanyAsync(link.CompanyId, ct);

            if (company.IsFailure)
                return Fail(company);

            var role = await _roleRepository.ValidateRoleAsync(link.RoleId, ct);

            if (role.IsFailure)
                return Fail(role);
        }

        _repository.Add(user);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Usuário criado com sucesso. Id: {UserId}", user.Id);

        var links = await _repository.ListLinksAsync([user.Id], ct);

        return Result<UserResponse>.Ok(UserResponse.From(user, links));
    }

    private Result<UserResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao criar usuário: {Error}", result.Error);
        return Result<UserResponse>.Fail(result.Error, result.ErrorType);
    }
}
