using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;
using CategoryEntity = Erp.Domain.Entities.Category;

namespace Erp.Application.Commands.Categories.CreateCategory;

public sealed class CreateCategoryHandler : IRequestHandler<CreateCategoryCommand, Result<CategoryResponse>>
{
    private readonly ICategoryRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreateCategoryHandler> _logger;

    public CreateCategoryHandler(ICategoryRepository repository, IUnitOfWork unitOfWork, ILogger<CreateCategoryHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<CategoryResponse>> Handle(CreateCategoryCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Criando a categoria {Name}", command.Name);

        var parent = await _repository.FindOptionalAsync(command.ParentCategoryId, ct);

        if (parent.IsFailure)
            return Fail(parent);

        var created = CategoryEntity.Create(command.Name, parent.Value, command.MarkupPercent);

        if (created.IsFailure)
            return Fail(created);

        var category = created.Value!;
        var available = await _repository.ValidateNameAvailableAsync(category.Name, category.ParentCategoryId, null, ct);

        if (available.IsFailure)
            return Fail(available);

        _repository.Add(category);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Categoria criada com sucesso. Id: {CategoryId}", category.Id);

        return Result<CategoryResponse>.Ok(CategoryResponse.From(category));
    }

    private Result<CategoryResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao criar categoria: {Error}", result.Error);
        return Result<CategoryResponse>.Fail(result.Error, result.ErrorType);
    }
}
