using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Categories;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Product.CreateProduct;

public sealed class CreateProductHandler : IRequestHandler<CreateProductCommand, Result<ProductResponse>>
{
    private readonly IProductRepository _repository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ILogger<CreateProductHandler> _logger;

    public CreateProductHandler(IProductRepository repository, ICategoryRepository categoryRepository, ILogger<CreateProductHandler> logger)
    {
        _repository = repository;
        _categoryRepository = categoryRepository;
        _logger = logger;
    }

    public async Task<Result<ProductResponse>> Handle(CreateProductCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Handling CreateProductCommand para o product: {ProductName}", command.Name);

        if (command.Barcode is not null)
        {
            var existsBarcode =  await _repository.ExistsBarcodeAsync(command.Barcode, ct);
            if (existsBarcode)
            {
                _logger.LogWarning("O código de barras {Barcode} já existe.", command.Barcode);
                return Result<ProductResponse>.Fail("O código de barras já existe.");
            }
        }

        var productResult = Erp.Domain.Entities.Product.Create(command.Name, command.Type, command.Brand, command.Barcode);


        if (productResult.IsFailure)
        {
            _logger.LogWarning("Falha ao criar o produto: {Error}", productResult.Error);
            return Result<ProductResponse>.Fail(productResult.Error);
        }

        var product = productResult.Value!;

        if (command.CategoryId is not null)
        {
            var category = await _categoryRepository.FindOptionalAsync(command.CategoryId, ct);

            if (category.IsFailure)
            {
                _logger.LogWarning("Falha ao criar o produto: {Error}", category.Error);
                return Result<ProductResponse>.Fail(category.Error, category.ErrorType);
            }

            product.SetCategory(category.Value);
        }

        try
        {
            await _repository.AddAsync(product, ct);
        }
        catch (DuplicateRecordException)
        {
            _logger.LogWarning("O código de barras {Barcode} já existe.", command.Barcode);
            return Result<ProductResponse>.Fail("O código de barras já existe.", ErrorType.Conflict);
        }

        _logger.LogInformation("Product criado com sucesso. Id: {ProductId}", product.Id);

        var current = product.CurrentPrice;

        var response = new ProductResponse(
            Id: product.Id,
            Barcode: product.Barcode,
            Name: product.Name,
            Brand: product.Brand,
            Type: product.Type,
            ImageUrl: product.ImageUrl,
            CurrentPrice: current is null
                ? null
                : new SellingPriceResponse(current.Id, current.Price, current.CreatedAt, current.CompanyId),
            CreatedAt: product.CreatedAt,
            UpdatedAt: product.UpdatedAt,
            Blocks: ProductBlockResponse.From(product),
            CategoryId: product.CategoryId,
            Packagings: []
            );

        return Result<ProductResponse>.Ok(response);

    }
}
