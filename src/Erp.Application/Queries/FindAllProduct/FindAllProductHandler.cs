using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.FindAllProduct;

public sealed class FindAllProductHandler : IRequestHandler<FindAllProductQuery, Result<PaginationResponse<ProductResponse>>>
{
    private readonly IProductRepository _repository;
    private readonly ILogger<FindAllProductHandler> _logger;
    private readonly IStorageService _storage;
    private readonly ICompanyRepository _companyRepository;
    public FindAllProductHandler(IProductRepository repository, ILogger<FindAllProductHandler> logger, IStorageService storage, ICompanyRepository companyRepository)
    {
        _repository = repository;
        _logger = logger;
        _storage = storage;
        _companyRepository = companyRepository;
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

        var result = company is null
            ? await _repository.ListAllAsync(query.Page, query.PageSize, ct)
            : await _repository.ListAllAsync(query.Page, query.PageSize, company, ct);

        _logger.LogInformation("Produtos listados. Total: {TotalCount}, Página: {PageNumber}, Tamanho da página: {PageSize}", result.TotalCount, result.Page, result.PageSize);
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
            p.CategoryId
            );
        }).ToList();

        return Result<PaginationResponse<ProductResponse>>.Ok(
            new PaginationResponse<ProductResponse>(productResponses, result.Page, result.PageSize, result.TotalCount));
    }
}
