using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Categories;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Products.SetProductCategory;

public sealed class SetProductCategoryHandler : IRequestHandler<SetProductCategoryCommand, Result>
{
    private readonly IProductRepository _repository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<SetProductCategoryHandler> _logger;

    public SetProductCategoryHandler(
        IProductRepository repository,
        ICategoryRepository categoryRepository,
        IUnitOfWork unitOfWork,
        ILogger<SetProductCategoryHandler> logger)
    {
        _repository = repository;
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(SetProductCategoryCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Classificando o produto {ProductId} em {CategoryId}", command.ProductId, command.CategoryId);

        var product = await _repository.FindForUpdateAsync(command.ProductId, ct);

        if (product is null)
            return Fail(Result.Fail($"Produto {command.ProductId} não encontrado.", ErrorType.NotFound));

        var category = await _categoryRepository.FindOptionalAsync(command.CategoryId, ct);

        if (category.IsFailure)
            return Fail(category);

        product.SetCategory(category.Value);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        return saved.IsFailure ? Fail(saved) : saved;
    }

    private Result Fail(Result result)
    {
        _logger.LogWarning("Falha ao classificar produto: {Error}", result.Error);
        return Result.Fail(result.Error, result.ErrorType);
    }
}
