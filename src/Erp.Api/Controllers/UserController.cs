using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Application.Commands.Users.AddUserCompany;
using Erp.Application.Commands.Users.ChangeUserCompanyRole;
using Erp.Application.Commands.Users.ChangeUserPassword;
using Erp.Application.Commands.Users.CreateUser;
using Erp.Application.Commands.Users.DisableUser;
using Erp.Application.Commands.Users.EnableUser;
using Erp.Application.Commands.Users.RemoveUserCompany;
using Erp.Application.Commands.Users.UpdateUser;
using Erp.Application.DTOs.Requests;
using Erp.Application.Queries.Users.FindAllUser;
using Erp.Application.Queries.Users.FindUser;

namespace Erp.Api.Controllers;

public sealed class UserController : ApiControllerBase
{
    public UserController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost]
    public Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken ct = default)
        => SendAsync(
            new CreateUserCommand(request.Name, request.Login, request.Password, request.Companies),
            ct,
            user => CreatedAtAction(nameof(GetById), new { id = user.Id }, user));

    [HttpPut("{id:int}")]
    public Task<IActionResult> Update([FromRoute] int id, [FromBody] UpdateUserRequest request, CancellationToken ct = default)
        => SendAsync(new UpdateUserCommand(id, request.Name, request.Login), ct);

    [HttpPut("{id:int}/password")]
    public Task<IActionResult> ChangePassword([FromRoute] int id, [FromBody] ChangeUserPasswordRequest request, CancellationToken ct = default)
        => SendAsync(new ChangeUserPasswordCommand(id, request.NewPassword), ct);

    [HttpPatch("{id:int}/disable")]
    public Task<IActionResult> Disable([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new DisableUserCommand(id), ct);

    [HttpPatch("{id:int}/enable")]
    public Task<IActionResult> Enable([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new EnableUserCommand(id), ct);

    [HttpPost("{id:int}/companies")]
    public Task<IActionResult> AddCompany([FromRoute] int id, [FromBody] UserCompanyRequest request, CancellationToken ct = default)
        => SendAsync(
            new AddUserCompanyCommand(id, request.CompanyId, request.RoleId),
            ct,
            user => CreatedAtAction(nameof(GetById), new { id = user.Id }, user));

    [HttpPut("{id:int}/companies/{companyId:int}")]
    public Task<IActionResult> ChangeCompanyRole([FromRoute] int id, [FromRoute] int companyId, [FromBody] ChangeUserCompanyRoleRequest request, CancellationToken ct = default)
        => SendAsync(new ChangeUserCompanyRoleCommand(id, companyId, request.RoleId), ct);

    [HttpDelete("{id:int}/companies/{companyId:int}")]
    public Task<IActionResult> RemoveCompany([FromRoute] int id, [FromRoute] int companyId, CancellationToken ct = default)
        => SendAsync(new RemoveUserCompanyCommand(id, companyId), ct);

    [HttpGet("{id:int}")]
    public Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindUserQuery(id), ct);

    [HttpGet]
    public Task<IActionResult> GetAll([FromQuery] FindAllUserRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllUserQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                CompanyId = request.CompanyId,
                IncludeDisabled = request.IncludeDisabled
            },
            ct);
}
