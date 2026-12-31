using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Suppliers.UpdateSupplier;

public sealed record UpdateSupplierCommand(
    int Id,
    string Name,
    string Cnpj,
    string Phone,
    string Email) : IRequest<Result<SupplierResponse>>;
