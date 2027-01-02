using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.Commands.Categories;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Application.Queries.Pricing;
using Erp.Application.Services;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Products.FindAllProduct;

public sealed class FindAllProductHandler : IRequestHandler<FindAllProductQuery, Result<PaginationResponse<ProductResponse>>>
{
    private readonly IProductRepository _repository;
    private readonly ILogger<FindAllProductHandler> _logger;
    private readonly IStorageService _storage;
    private readonly ICompanyRepository _companyRepository;
    private readonly ICategoryRepository _categoryRepository;

    private readonly IStockRepository _stockRepository;

    public FindAllProductHandler(IProductRepository repository, ILogger<FindAllProductHandler> logger, IStorageService storage, ICompanyRepository companyRepository, ICategoryRepository categoryRepository, IStockRepository stockRepository)
    {
        _stockRepository = stockRepository;
        _repository = repository;
        _logger = logger;
        _storage = storage;
        _companyRepository = companyRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<Result<PaginationResponse<ProductResponse>>> Handle(FindAllProductQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Buscando todos os produtos. Página: {PageNumber}, Tamanho da página: {PageSize}", query.Page, query.PageSize);

        Company? company = null;

        if (query.CompanyId is int companyId)
        {
            var companyResult = await _companyRepository.FindActiveCompanyAsync(companyId, _logger, ct);

            if (companyResult.IsFailure)
                return Result<PaginationResponse<ProductResponse>>.Fail(companyResult.Error);

            company = companyResult.Value;
        }

        IReadOnlyCollection<int>? categoryIds = null;

        if (query.CategoryId is int categoryId)
        {
            var categories = new CategoryIndex(await _categoryRepository.ListAllAsync(ct));

            if (!categories.Contains(categoryId))
                return Result<PaginationResponse<ProductResponse>>.Fail(CategoryRules.NotFound(categoryId).Error, ErrorType.NotFound);

            categoryIds = categories.WithDescendants(categoryId);
        }

        var hasFilter = categoryIds is not null || query.Blocked is not null || query.WithoutPrice || !string.IsNullOrWhiteSpace(query.Search);

        var result = hasFilter
            ? await _repository.SearchAsync(query.Page, query.PageSize, company, query.Search, categoryIds, query.Blocked, query.WithoutPrice, ct)
            : company is null
                ? await _repository.ListAllAsync(query.Page, query.PageSize, ct)
                : await _repository.ListAllAsync(query.Page, query.PageSize, company, ct);

        _logger.LogInformation("Produtos listados. Total: {TotalCount}, Página: {PageNumber}, Tamanho da página: {PageSize}", result.TotalCount, result.Page, result.PageSize);
        var stock = company is null
            ? null
            : await _stockRepository.QuantitiesAsync(company.Id, result.Items.Select(p => p.Id).ToList(), ct);

        var productResponses = result.Items.Select(p =>
        {
            var current = company is null
                ? p.CurrentPrice
                : p.GetCurrentPriceForCompany(company);

            return new ProductResponse(
            p.Id,
            p.Barcode,
            p.Name,
            p.Brand,
            p.Type,
            p.ImageUrl is null 
                ? null
                : _storage.GetPublicUrl(p.ImageUrl),
            current is null 
                ? null 
                : new SellingPriceResponse(
                    current.Id,
                    current.Price,
                    current.CreatedAt,
                    current.CompanyId
                ),
            p.CreatedAt,
            p.UpdatedAt,
            ProductBlockResponse.From(p),
            p.CategoryId,
            stock?.GetValueOrDefault(p.Id),
            p.SaleMultiple,
            ProductPackagingResponse.From(p, company)
            );
        }).ToList();

        return Result<PaginationResponse<ProductResponse>>.Ok(
            new PaginationResponse<ProductResponse>(productResponses, result.Page, result.PageSize, result.TotalCount));
    }
}
