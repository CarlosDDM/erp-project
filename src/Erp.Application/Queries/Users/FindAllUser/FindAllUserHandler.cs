using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Users.FindAllUser;

public sealed class FindAllUserHandler : IRequestHandler<FindAllUserQuery, Result<PaginationResponse<UserResponse>>>
{
    private readonly IUserRepository _repository;
    private readonly ILogger<FindAllUserHandler> _logger;

    public FindAllUserHandler(IUserRepository repository, ILogger<FindAllUserHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PaginationResponse<UserResponse>>> Handle(FindAllUserQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Listando usuários. Página: {PageNumber}, Tamanho da página: {PageSize}", query.Page, query.PageSize);

        var result = await _repository.ListAllAsync(
            query.Page, query.PageSize, query.CompanyId, query.IncludeDisabled, ct);

        var links = result.Items.Count == 0
            ? []
            : await _repository.ListLinksAsync(result.Items.Select(u => u.Id).ToArray(), ct);

        var items = result.Items.Select(u => UserResponse.From(u, links)).ToList();

        return Result<PaginationResponse<UserResponse>>.Ok(
            new PaginationResponse<UserResponse>(items, result.Page, result.PageSize, result.TotalCount));
    }
}
