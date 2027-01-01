using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Pricing.FindPricing;

/// <summary>MarkupPercent simula outro markup sem gravar nada.</summary>
public sealed record FindPricingQuery(int ProductId, int CompanyId, decimal? MarkupPercent) : IRequest<Result<PricingResponse>>;
