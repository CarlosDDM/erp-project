using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Categories.UpdateCategory;

public sealed class UpdateCategoryHandler : IRequestHandler<UpdateCategoryCommand, Result<CategoryResponse>>
{
    private readonly ICategoryRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UpdateCategoryHandler> _logger;

    public UpdateCategoryHandler(ICategoryRepository repository, IUnitOfWork unitOfWork, ILogger<UpdateCategoryHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<CategoryResponse>> Handle(UpdateCategoryCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Atualizando a categoria {CategoryId}", command.Id);

        var category = await _repository.FindForUpdateAsync(command.Id, ct);

        if (category is null)
            return Fail(CategoryRules.NotFound(command.Id));

        var parent = await _repository.FindOptionalAsync(command.ParentCategoryId, ct);

        if (parent.IsFailure)
            return Fail(parent);

        var updated = category.Update(command.Name, parent.Value, command.MarkupPercent);

        if (updated.IsFailure)
            return Fail(updated);

        var available = await _repository.ValidateNameAvailableAsync(category.Name, category.ParentCategoryId, category.Id, ct);

        if (available.IsFailure)
            return Fail(available);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Categoria atualizada com sucesso. Id: {CategoryId}", category.Id);

        return Result<CategoryResponse>.Ok(CategoryResponse.From(category));
    }

    private Result<CategoryResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao atualizar categoria: {Error}", result.Error);
        return Result<CategoryResponse>.Fail(result.Error, result.ErrorType);
    }
}
