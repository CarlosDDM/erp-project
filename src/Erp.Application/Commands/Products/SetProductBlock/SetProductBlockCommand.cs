using MediatR;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Commands.Products.SetProductBlock;

/// <summary>Estado completo de um tipo de bloqueio; sem lojas e sem AllCompanies o produto fica liberado.</summary>
public sealed record SetProductBlockCommand(
    int ProductId,
    ProductBlockType Type,
    bool AllCompanies,
    List<int>? CompanyIds,
    string? Reason,
    int UserId) : IRequest<Result>;
