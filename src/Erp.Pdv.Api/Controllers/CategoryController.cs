using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Application.Queries.Categories.FindAllCategory;
using Erp.Pdv.Api.Responses;

namespace Erp.Pdv.Api.Controllers;

public sealed class CategoryController : ApiControllerBase
{
    public CategoryController(IMediator mediator) : base(mediator)
    {
    }

    /// <summary>Árvore dos departamentos, para as abas da prateleira.</summary>
    [HttpGet]
    [ProducesResponseType<List<PdvCategoryResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll(CancellationToken ct = default)
        => SendAsync(new FindAllCategoryQuery(), ct,
            tree => Ok(tree.Select(PdvCategoryResponse.From).ToList()));
}
