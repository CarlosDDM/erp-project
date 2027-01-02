using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Queries.Products.FindAllProduct;

public sealed record FindAllProductQuery() : PagedRequest, IRequest<Result<PaginationResponse<ProductResponse>>>
{
    public int? CompanyId { get; init; }

    /// <summary>Parte do nome ou da marca, ou o código de barras inteiro.</summary>
    public string? Search { get; init; }

    /// <summary>Departamento, seção ou categoria, com os níveis abaixo.</summary>
    public int? CategoryId { get; init; }

    /// <summary>Só os produtos com este bloqueio em alguma loja.</summary>
    public ProductBlockType? Blocked { get; init; }

    /// <summary>Só os produtos sem preço de venda na loja.</summary>
    public bool WithoutPrice { get; init; }
}
