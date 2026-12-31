using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.FindProductByBarcode;

public sealed record FindProductByBarcodeQuery(
    string Barcode,
    int? CompanyId = null
) : IRequest<Result<ProductResponse>>;
