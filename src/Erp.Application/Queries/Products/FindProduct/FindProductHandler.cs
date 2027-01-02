using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Application.Queries.Pricing;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Products.FindProduct;

public sealed class FindProductHandler : IRequestHandler<FindProductQuery, Result<ProductResponse>>
{
    private readonly IProductRepository _repository;
    private readonly ILogger<FindProductHandler> _logger;
    private readonly IStorageService _storage;
    private readonly ICompanyRepository _companyRepository;

    public FindProductHandler(IProductRepository repository, ILogger<FindProductHandler> logger, IStorageService storage, ICompanyRepository companyRepository)
    {
        _repository = repository;
        _logger = logger;
        _storage = storage;
        _companyRepository = companyRepository;
    }

    public async Task<Result<ProductResponse>> Handle(FindProductQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Buscando pedido. Id: {PedidoId}", query.Id);

        Company? company = null;

        if (query.CompanyId is int companyId)
        {
            var companyResult = await _companyRepository.FindActiveCompanyAsync(companyId, _logger, ct);

            if (companyResult.IsFailure)
                return Result<ProductResponse>.Fail(companyResult.Error);

            company = companyResult.Value;
        }

        var product = company is null
            ? await _repository.FirstOrDefaultAsync(query.Id, ct)
            : await _repository.FirstOrDefaultAsync(query.Id, company, ct);

        if (product is null)
        {
            _logger.LogWarning("Produto não encontrado. Id: {ProdutoId}", query.Id);
            return Result<ProductResponse>.Fail("Produto não encontrado."); 
        }

        var current = company is null
            ? product.CurrentPrice
            : product.GetCurrentPriceForCompany(company);

        var response = new ProductResponse(
            Id: product.Id,
            Barcode: product.Barcode,
            Name: product.Name,
            Brand: product.Brand,
            Type: product.Type,
            ImageUrl: product.ImageUrl is null ?
                null :
                _storage.GetPublicUrl(product.ImageUrl),
            CurrentPrice: current is null 
                ? null 
                : new SellingPriceResponse(current.Id, current.Price, current.CreatedAt, current.CompanyId),
            CreatedAt: product.CreatedAt,
            UpdatedAt: product.UpdatedAt,
            Blocks: ProductBlockResponse.From(product),
            CategoryId: product.CategoryId,
            SaleMultiple: product.SaleMultiple,
            Packagings: ProductPackagingResponse.From(product, company)
        );

        return Result<ProductResponse>.Ok(response);  
    }
}
