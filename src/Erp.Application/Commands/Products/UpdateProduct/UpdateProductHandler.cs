using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Products.UpdateProduct;

public sealed class UpdateProductHandler : IRequestHandler<UpdateProductCommand, Result<ProductResponse>>
{
    private readonly ILogger<UpdateProductHandler> _logger;
    private readonly IProductRepository _repository;
    private readonly IStorageService _storage;


    public UpdateProductHandler(ILogger<UpdateProductHandler> logger, IProductRepository repository, IStorageService storage)
    {
        _logger = logger;
        _repository = repository;
        _storage = storage;
    }

    public async Task<Result<ProductResponse>> Handle(UpdateProductCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Handling UpdateProductCommand para o produto: {ProductId}", command.Id);

        var product = await _repository.FirstOrDefaultAsync(command.Id, ct);
        if (product is null)
        {
            _logger.LogWarning("Produto com ID {ProductId} não encontrado.", command.Id);
            return Result<ProductResponse>.Fail("Produto não encontrado.");
        }

        if (command.Barcode is not null && command.Barcode != product.Barcode)
        {
            var existsBarcode = await _repository.ExistsBarcodeAsync(command.Barcode, ct);
            if (existsBarcode)
            {
                _logger.LogWarning("O código de barras {Barcode} já existe.", command.Barcode);
                return Result<ProductResponse>.Fail("O código de barras já existe.");
            }
        }

        var updateResult = product.Update(command.Name, command.Type, command.Brand, command.Barcode);
        if (updateResult.IsFailure)
        {
            _logger.LogWarning("Falha ao validar atualização do produto {ProductId}: {Error}", command.Id, updateResult.Error);
            return Result<ProductResponse>.Fail(updateResult.Error);
        }

        _logger.LogInformation("Salvando as alterações do produto com ID {ProductId}.", command.Id);
        Product? productUpdated;

        try
        {
            productUpdated = await _repository.UpdateAsync(product, ct);
        }
        catch (DuplicateRecordException)
        {
            _logger.LogWarning("O código de barras {Barcode} já existe.", command.Barcode);
            return Result<ProductResponse>.Fail("O código de barras já existe.", ErrorType.Conflict);
        }

        if (productUpdated is null)
        {
            _logger.LogError("Falha ao atualizar o produto com ID {ProductId}.", command.Id);
            return Result<ProductResponse>.Fail("Falha ao atualizar o produto.");
        }

        var current = productUpdated.CurrentPrice;

        var response = new ProductResponse(
            Id: productUpdated.Id,
            Barcode: productUpdated.Barcode,
            Name: productUpdated.Name,
            Brand: productUpdated.Brand,
            Type: productUpdated.Type,
            ImageUrl: productUpdated.ImageUrl is null 
                ? null
                : _storage.GetPublicUrl(productUpdated.ImageUrl),
            CurrentPrice: current is null
                ? null
                : new SellingPriceResponse(
                    current.Id,
                    current.Price, 
                    current.CreatedAt,
                    current.CompanyId
                    ),
            CreatedAt: productUpdated.CreatedAt,
            UpdatedAt: productUpdated.UpdatedAt,
            Blocks: ProductBlockResponse.From(productUpdated),
            CategoryId: productUpdated.CategoryId,
            SaleMultiple: productUpdated.SaleMultiple,
            Packagings: ProductPackagingResponse.From(productUpdated, null)
        );

      return Result<ProductResponse>.Ok(response);
    }
}
