using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Categories.DeleteCategory;

public sealed class DeleteCategoryHandler : IRequestHandler<DeleteCategoryCommand, Result>
{
    private readonly ICategoryRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<DeleteCategoryHandler> _logger;

    public DeleteCategoryHandler(ICategoryRepository repository, IUnitOfWork unitOfWork, ILogger<DeleteCategoryHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(DeleteCategoryCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Excluindo a categoria {CategoryId}", command.Id);

        var category = await _repository.FindForUpdateAsync(command.Id, ct);

        if (category is null)
            return Fail(CategoryRules.NotFound(command.Id));

        if (await _repository.IsInUseAsync(command.Id, ct))
            return Fail(Result.Fail("Há subníveis ou produtos ligados a este item.", ErrorType.Conflict));

        _repository.Remove(category);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        return saved.IsFailure ? Fail(saved) : saved;
    }

    private Result Fail(Result result)
    {
        _logger.LogWarning("Falha ao excluir categoria: {Error}", result.Error);
        return result;
    }
}
