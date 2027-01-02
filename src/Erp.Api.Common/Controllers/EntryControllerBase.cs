using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Companies.FindAllCompany;
using Erp.Application.Queries.Users.FindAllUser;

namespace Erp.Api.Common.Controllers;

/// <summary>A entrada dos serviços de balcão (PDV e Conferência). O cadastro de lojas e operadores é no Gerencial.</summary>
public abstract class EntryControllerBase : ApiControllerBase
{
    private const int PageSize = 100;

    private readonly IMediator _mediator;

    protected EntryControllerBase(IMediator mediator) : base(mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [ProducesResponseType<EntryResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken ct = default)
    {
        // A escolha precisa de todos: o registro 101 não pode ficar de fora. São poucos, então vai em fila.
        var companies = await AllAsync(async page =>
            (await _mediator.Send(new FindAllCompanyQuery { Page = page, PageSize = PageSize }, ct)).Value!);
        var users = await AllAsync(async page =>
            (await _mediator.Send(new FindAllUserQuery { Page = page, PageSize = PageSize }, ct)).Value!);

        return Ok(new EntryResponse(
            companies.Select(c => new EntryStoreResponse(c.Id, c.Name)).ToList(),
            users
                .Select(u => new EntryOperatorResponse(u.Id, u.Name, u.Companies.Select(c => c.CompanyId).ToList()))
                .ToList()));
    }

    private static async Task<List<T>> AllAsync<T>(Func<int, Task<PaginationResponse<T>>> read)
    {
        var page = await read(1);
        var items = page.Items.ToList();

        for (var number = 2; number <= page.TotalPages; number++)
            items.AddRange((await read(number)).Items);

        return items;
    }
}
