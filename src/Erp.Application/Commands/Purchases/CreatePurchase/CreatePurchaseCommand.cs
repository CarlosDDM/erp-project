using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Purchases.CreatePurchase;

public sealed record CreatePurchaseCommand(
    int CompanyId,
    int SupplierId,
    int UserId,
    List<PurchaseItemRequest> Items) : IRequest<Result<CreatedPurchaseResponse>>;
