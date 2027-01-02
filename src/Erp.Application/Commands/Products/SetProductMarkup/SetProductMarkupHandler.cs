using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Products.SetProductMarkup;

public sealed class SetProductMarkupHandler : IRequestHandler<SetProductMarkupCommand, Result>
{
    private readonly IProductRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<SetProductMarkupHandler> _logger;

    public SetProductMarkupHandler(IProductRepository repository, IUnitOfWork unitOfWork, ILogger<SetProductMarkupHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(SetProductMarkupCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Definindo o markup do produto {ProductId}", command.ProductId);

        var product = await _repository.FindForUpdateAsync(command.ProductId, ct);

        if (product is null)
            return Fail(Result.Fail($"Produto {command.ProductId} não encontrado.", ErrorType.NotFound));

        var changed = product.SetMarkup(command.MarkupPercent);

        if (changed.IsFailure)
            return Fail(changed);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        return saved.IsFailure ? Fail(saved) : saved;
    }

    private Result Fail(Result result)
    {
        _logger.LogWarning("Falha ao definir markup: {Error}", result.Error);
        return result;
    }
}
