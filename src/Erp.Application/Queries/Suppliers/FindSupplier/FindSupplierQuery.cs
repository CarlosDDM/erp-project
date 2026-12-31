using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Suppliers.FindSupplier;

public sealed record FindSupplierQuery(int Id) : IRequest<Result<SupplierResponse>>;
