using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Application.Services;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;
using Erp.Domain.Rules;

namespace Erp.Application.Queries.Pricing.FindPricing;

public sealed class FindPricingHandler : IRequestHandler<FindPricingQuery, Result<PricingResponse>>
{
    private readonly IPricingRepository _repository;
    private readonly ICompanyRepository _companyRepository;
    private readonly ICategoryRepository _categoryRepository;

    public FindPricingHandler(IPricingRepository repository, ICompanyRepository companyRepository, ICategoryRepository categoryRepository)
    {
        _repository = repository;
        _companyRepository = companyRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<Result<PricingResponse>> Handle(FindPricingQuery query, CancellationToken ct)
    {
        var markup = PriceMath.ValidateMarkup(query.MarkupPercent);

        if (markup.IsFailure)
            return Result<PricingResponse>.Fail(markup.Error);

        var company = await _companyRepository.FirstOrDefaultAsync(query.CompanyId, ct);

        if (company is null)
            return Result<PricingResponse>.Fail(CompanyPriceLookup.CompanyNotFound, ErrorType.NotFound);

        var pricing = (await _repository.ListAsync(company, query.ProductId, ct: ct)).FirstOrDefault();

        if (pricing is null)
            return Result<PricingResponse>.Fail($"Produto {query.ProductId} não encontrado.", ErrorType.NotFound);

        var categories = new CategoryIndex(await _categoryRepository.ListAllAsync(ct));

        return Result<PricingResponse>.Ok(PricingResponse.From(pricing, categories, query.MarkupPercent));
    }
}
