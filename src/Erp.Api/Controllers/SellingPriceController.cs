using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.SellingPrices.CreateSellingPrice;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;

namespace Erp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status500InternalServerError)]
public class SellingPriceController : Controller
{
    private readonly IMediator _mediator;
    private readonly ILogger<SellingPriceController> _logger;
    private readonly IValidator<CreateSellingPriceCommand> _createValidator;

    public SellingPriceController(IMediator mediator, ILogger<SellingPriceController> logger, IValidator<CreateSellingPriceCommand> createValidator)
    {
        _mediator = mediator;
        _logger = logger;
        _createValidator = createValidator;
    }

    [HttpPost]
    [ProducesResponseType<SellingPriceResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateSellingPrice([FromBody] CreateSellingPriceRequest request, CancellationToken ct = default)
    {
        _logger.LogInformation("Recebida a requisição para criar um novo sellingPrice: {ProductId}", request.ProductId);
        var command = new CreateSellingPriceCommand(request.ProductId, request.Price, request.CompanyId);

        var validationResult = await _createValidator.ValidateAsync (command, ct);

        if (!validationResult.IsValid)
        {
            _logger.LogWarning("Validação de dados falhou para o ProductId: {ProductId}, Erros: {Erros}", request.ProductId, validationResult.Errors);
            return BadRequest(new
            {
                status = 400,
                message = "Falha na validação dos dados.",
                errors = validationResult.Errors.Select(e => e.ErrorMessage)
            });
        }

        var result = await _mediator.Send(command, ct);

        if (result.IsFailure)
        {
            _logger.LogWarning("Não foi possivel fazer a criação do SellingPrice: {Error}", result.Error);
            return BadRequest(new
            {
                status = 400,
                message = result.Error
            });
        }

        _logger.LogInformation("SellingPrice criado com sucesso. Id: {Id}", result.Value!.Id);
        return CreatedAtAction(nameof(ProductController.GetProductById), "Product",
          new { id = request.ProductId }, result.Value);
    }
}
