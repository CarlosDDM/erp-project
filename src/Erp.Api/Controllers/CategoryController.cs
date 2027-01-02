using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.Categories.CreateCategory;
using Erp.Application.Commands.Categories.DeleteCategory;
using Erp.Application.Commands.Categories.UpdateCategory;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Categories.FindAllCategory;

namespace Erp.Api.Controllers;

public sealed class CategoryController : ApiControllerBase
{
    public CategoryController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Create([FromBody] SaveCategoryRequest request, CancellationToken ct = default)
        => SendAsync(
            new CreateCategoryCommand(request.Name, request.ParentCategoryId, request.MarkupPercent),
            ct,
            category => StatusCode(StatusCodes.Status201Created, category));

    [HttpPut("{id:int}")]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Update([FromRoute] int id, [FromBody] SaveCategoryRequest request, CancellationToken ct = default)
        => SendAsync(new UpdateCategoryCommand(id, request.Name, request.ParentCategoryId, request.MarkupPercent), ct);

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Delete([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new DeleteCategoryCommand(id), ct);

    /// <summary>Árvore completa: departamentos, com suas seções e categorias.</summary>
    [HttpGet]
    [ProducesResponseType<List<CategoryTreeResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll(CancellationToken ct = default)
        => SendAsync(new FindAllCategoryQuery(), ct);
}
