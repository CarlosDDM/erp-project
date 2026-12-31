using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Roles.FindAllRole;

public sealed class FindAllRoleHandler : IRequestHandler<FindAllRoleQuery, Result<List<RoleResponse>>>
{
    private readonly IRoleRepository _repository;
    private readonly ILogger<FindAllRoleHandler> _logger;

    public FindAllRoleHandler(IRoleRepository repository, ILogger<FindAllRoleHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<List<RoleResponse>>> Handle(FindAllRoleQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Listando perfis");

        var roles = await _repository.ListAllAsync(ct);

        return Result<List<RoleResponse>>.Ok(roles.Select(RoleResponse.From).ToList());
    }
}
