using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Purchases.FindPurchase;

public sealed record FindPurchaseQuery(int Id) : IRequest<Result<PurchaseResponse>>;
