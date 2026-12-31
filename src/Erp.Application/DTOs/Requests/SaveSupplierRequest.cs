namespace Erp.Application.DTOs.Requests;

public sealed record SaveSupplierRequest(
    string Name,
    string Cnpj,
    string Phone,
    string Email
);
