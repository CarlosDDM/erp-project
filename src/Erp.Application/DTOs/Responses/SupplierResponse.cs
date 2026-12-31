using Erp.Domain.Entities;

namespace Erp.Application.DTOs.Responses;

public sealed record SupplierResponse(
    int Id,
    string Name,
    string Cnpj,
    string Phone,
    string Email,
    bool IsDisabled,
    DateTime CreatedAt,
    DateTime? UpdatedAt
)
{
    public static SupplierResponse From(Supplier supplier) => new(
        supplier.Id,
        supplier.Name,
        supplier.Cnpj,
        supplier.Phone,
        supplier.Email,
        supplier.IsDisabled,
        supplier.CreatedAt,
        supplier.UpdatedAt);
}
