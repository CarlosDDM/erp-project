using MediatR;
using Erp.Application.Commands.Categories;
using Erp.Application.DTOs.Responses;
using Erp.Application.Services;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Pricing.FindAllPricing;

public sealed class FindAllPricingHandler : IRequestHandler<FindAllPricingQuery, Result<PaginationResponse<PricingResponse>>>
{
    private readonly IPricingRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly ICategoryRepository _categoryRepository;

    public FindAllPricingHandler(IPricingRepository repository, ICompanyRepository companyRepository, ICategoryRepository categoryRepository)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<Result<PaginationResponse<PricingResponse>>> Handle(FindAllPricingQuery query, CancellationToken ct)
    {
        var company = await _companyRepository.FirstOrDefaultAsync(query.CompanyId, ct);

        if (company is null)
            return Fail(CompanyPriceLookup.CompanyNotFound);

        var categories = new CategoryIndex(await _categoryRepository.ListAllAsync(ct));

        if (query.CategoryId is int categoryId && !categories.Contains(categoryId))
            return Fail(CategoryRules.NotFound(categoryId).Error);

        var categoryIds = query.CategoryId is int id ? categories.WithDescendants(id) : null;
        var pricing = await _repository.ListAsync(company, null, query.Search, categoryIds, ct);

        // O recomendado depende do markup herdado, por isso o filtro e a página são aplicados aqui.
        var rows = pricing
            .Select(p => PricingResponse.From(p, categories))
            .Where(p => !query.OnlyBelowRecommended || p.RecommendedPrice > (p.CurrentPrice ?? 0))
            .ToList();

        // No filtro, o que dá prejuízo vem na frente: o resumo só lê a primeira página.
        if (query.OnlyBelowRecommended)
            rows = rows.OrderBy(p => p.CurrentPrice < p.NetCost ? 0 : 1).ToList();

        var page = rows.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList();

        return Result<PaginationResponse<PricingResponse>>.Ok(
            new PaginationResponse<PricingResponse>(page, query.Page, query.PageSize, rows.Count));
    }

    private static Result<PaginationResponse<PricingResponse>> Fail(string error)
        => Result<PaginationResponse<PricingResponse>>.Fail(error, ErrorType.NotFound);
}
