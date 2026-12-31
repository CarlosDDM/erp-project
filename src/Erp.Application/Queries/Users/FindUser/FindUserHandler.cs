using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Users.FindUser;

public sealed class FindUserHandler : IRequestHandler<FindUserQuery, Result<UserResponse>>
{
    private readonly IUserRepository _repository;
    private readonly ILogger<FindUserHandler> _logger;

    public FindUserHandler(IUserRepository repository, ILogger<FindUserHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<UserResponse>> Handle(FindUserQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Buscando usuário: {UserId}", query.Id);

        var user = await _repository.FirstOrDefaultAsync(query.Id, ct);

        if (user is null)
        {
            _logger.LogWarning("Usuário {UserId} não encontrado.", query.Id);
            return Result<UserResponse>.Fail("Usuário não encontrado.", ErrorType.NotFound);
        }

        var links = await _repository.ListLinksAsync([user.Id], ct);

        return Result<UserResponse>.Ok(UserResponse.From(user, links));
    }
}
