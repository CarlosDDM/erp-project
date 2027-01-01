using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Categories.FindAllCategory;

public sealed class FindAllCategoryHandler : IRequestHandler<FindAllCategoryQuery, Result<List<CategoryTreeResponse>>>
{
    private readonly ICategoryRepository _repository;

    public FindAllCategoryHandler(ICategoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<List<CategoryTreeResponse>>> Handle(FindAllCategoryQuery query, CancellationToken ct)
        => Result<List<CategoryTreeResponse>>.Ok(CategoryTreeResponse.Build(await _repository.ListAllAsync(ct)));
}
