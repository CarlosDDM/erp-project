using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Responses;
using Erp.Domain.Common;

namespace Erp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status500InternalServerError)]
public abstract class ApiControllerBase : ControllerBase
{
    private readonly IMediator _mediator;

    protected ApiControllerBase(IMediator mediator)
    {
        _mediator = mediator;
    }

    protected async Task<IActionResult> SendAsync<T>(IRequest<Result<T>> request, CancellationToken ct, Func<T, IActionResult>? onSuccess = null)
    {
        var invalid = await ValidateAsync(request, ct);

        if (invalid is not null)
            return invalid;

        var result = await _mediator.Send(request, ct);

        if (result.IsFailure)
            return Failure(result);

        return onSuccess is null ? Ok(result.Value) : onSuccess(result.Value!);
    }

    protected async Task<IActionResult> SendAsync(IRequest<Result> request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);

        if (invalid is not null)
            return invalid;

        var result = await _mediator.Send(request, ct);

        return result.IsFailure ? Failure(result) : NoContent();
    }

    private async Task<IActionResult?> ValidateAsync(object request, CancellationToken ct)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(request.GetType());

        if (HttpContext.RequestServices.GetService(validatorType) is not IValidator validator)
            return null;

        var validation = await validator.ValidateAsync(new ValidationContext<object>(request), ct);

        if (validation.IsValid)
            return null;

        return BadRequest(ErrorResponse.Validation(validation.Errors.Select(e => e.ErrorMessage)));
    }

    private ObjectResult Failure(Result result)
    {
        var status = result.ErrorType switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        return StatusCode(status, new ErrorResponse(status, result.Error));
    }
}
