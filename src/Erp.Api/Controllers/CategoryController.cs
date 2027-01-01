using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Application.Commands.Categories.CreateCategory;
using Erp.Application.Commands.Categories.DeleteCategory;
using Erp.Application.Commands.Categories.UpdateCategory;
using Erp.Application.DTOs.Requests;
using Erp.Application.Queries.Categories.FindAllCategory;

namespace Erp.Api.Controllers;

public sealed class CategoryController : ApiControllerBase
{
    public CategoryController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost]
    public Task<IActionResult> Create([FromBody] SaveCategoryRequest request, CancellationToken ct = default)
        => SendAsync(
            new CreateCategoryCommand(request.Name, request.ParentCategoryId, request.MarkupPercent),
            ct,
            category => StatusCode(StatusCodes.Status201Created, category));

    [HttpPut("{id:int}")]
    public Task<IActionResult> Update([FromRoute] int id, [FromBody] SaveCategoryRequest request, CancellationToken ct = default)
        => SendAsync(new UpdateCategoryCommand(id, request.Name, request.ParentCategoryId, request.MarkupPercent), ct);

    [HttpDelete("{id:int}")]
    public Task<IActionResult> Delete([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new DeleteCategoryCommand(id), ct);

    /// <summary>Árvore completa: departamentos, com suas seções e categorias.</summary>
    [HttpGet]
    public Task<IActionResult> GetAll(CancellationToken ct = default)
        => SendAsync(new FindAllCategoryQuery(), ct);
}
