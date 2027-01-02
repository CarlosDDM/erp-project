using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Products.DeleteProduct;

public sealed class DeleteProductHandler : IRequestHandler<DeleteProductCommand, Result>
{
    private readonly IProductRepository _repository;
    private readonly ILogger<DeleteProductHandler> _logger;

    public DeleteProductHandler(IProductRepository repository, ILogger<DeleteProductHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }
    public async Task<Result> Handle(DeleteProductCommand command, CancellationToken ct)
    {
        var product = await _repository.FirstOrDefaultAsync(command.Id, ct);

        if (product is null)
        {
            _logger.LogWarning("Product com id {ProductId} não encontrado.", command.Id);
            return Result.Fail("Produto não encontrado.");   
        }

        var result = product.MarkAsDeleted();

        if (result.IsFailure)
        {
            _logger.LogError("Erro ao deletar o produto com id {ProductId}.", command.Id);
            return Result.Fail(result.Error);
        }

        var deleted = await _repository.SoftDeleteAsync(product, ct);

        if (!deleted)
        {
            _logger.LogError("Erro ao deletar o produto com id {ProductId}.", command.Id);
            return Result.Fail("Erro ao deletar o produto.");
        }

        return Result.Ok();
    }
}
