using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Suppliers.CreateSupplier;

public sealed record CreateSupplierCommand(
    string Name,
    string Cnpj,
    string Phone,
    string Email) : IRequest<Result<SupplierResponse>>;
