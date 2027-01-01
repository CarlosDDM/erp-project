using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Responses;
using Erp.Application.Commands.Product.CreateProduct;
using Erp.Application.Commands.Product.DeleteProduct;
using Erp.Application.Commands.Product.SetProductBlock;
using Erp.Application.Commands.Product.SetProductCategory;
using Erp.Application.Commands.Product.SetProductMarkup;
using Erp.Application.Commands.Product.UpdateProduct;
using Erp.Application.Commands.Product.UpdateProductImage;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.FindAllProduct;
using Erp.Application.Queries.FindProduct;
using Erp.Application.Queries.FindProductByBarcode;
using Erp.Application.Queries;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status500InternalServerError)]
public sealed class ProductController : Controller
{
    private readonly IMediator _mediator;
    private readonly ILogger<ProductController> _logger;
    private readonly IValidator<CreateProductCommand> _validator;
    private readonly IValidator<DeleteProductCommand> _deleteValidator;
    private readonly IValidator<FindProductQuery> _findValidator;
    private readonly IValidator<FindProductByBarcodeQuery> _findByBarcodeValidator;
    private readonly IValidator<UpdateProductCommand> _updateProductValidator;
    private readonly IValidator<FindAllProductQuery> _findAllValidator;
    private readonly IValidator<UpdateProductImageCommand> _updateProductImageValidator;
    private readonly IValidator<SetProductBlockCommand> _blockValidator;

    public ProductController
        (
            IMediator mediator,
            ILogger<ProductController> logger,
            IValidator<CreateProductCommand> validator,
            IValidator<DeleteProductCommand> deleteValidator,
            IValidator<FindProductQuery> findValidator,
            IValidator<FindProductByBarcodeQuery> findByBarcodeValidator,
            IValidator<UpdateProductCommand> updateProductValidator,
            IValidator<FindAllProductQuery> findAllValidator,
            IValidator<UpdateProductImageCommand> updateProductImageValidator,
            IValidator<SetProductBlockCommand> blockValidator
        )
    {
        _mediator = mediator;
        _logger = logger;
        _validator = validator;
        _deleteValidator = deleteValidator;
        _findValidator = findValidator;
        _findByBarcodeValidator = findByBarcodeValidator;
        _updateProductValidator = updateProductValidator;
        _findAllValidator = findAllValidator;
        _updateProductImageValidator = updateProductImageValidator;
        _blockValidator = blockValidator;
    }

    [HttpPost]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductRequest request, CancellationToken ct = default)
    {
        _logger.LogInformation("Recebida a requisição para criar um novo produto: {ProductName}", request.Name);
        var command = new CreateProductCommand(
            request.Name,
            request.Type,
            request.Brand,
            request.Barcode,
            request.CategoryId
        );

        var validationResult = await _validator.ValidateAsync(command, ct);

        if (!validationResult.IsValid)
        {
            _logger.LogWarning("Validação falhou para o produto: {ProductName}. Erros: {Errors}", request.Name, validationResult.Errors);
            return BadRequest(new
            {
                status = 400,
                message = "Falha na validação do produto.",
                errors = validationResult.Errors.Select(e => e.ErrorMessage)
            });
        }

        var result = await _mediator.Send(command, ct);

        if (result.IsFailure)
        {
            _logger.LogWarning("Falha ao criar o produto: {Error}", result.Error);
            if (result.Error.Contains("já existe"))
            {
                return Conflict(new
                {
                    status = 409,
                    message = result.Error
                });
            }

            return BadRequest(new 
            {
                status = 400,
                message = result.Error
            });
        }

        _logger.LogInformation("Produto criado com sucesso. Id: {ProductId}", result.Value!.Id);
        return CreatedAtAction(nameof(GetProductById), new { id = result.Value.Id }, result.Value);
    }

    [HttpGet]
    [ProducesResponseType<PaginationResponse<ProductResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllProducts([FromQuery] FindAllProductRequest request, CancellationToken ct = default)
    {
        var query = new FindAllProductQuery
        {
            Page = request.Page,
            PageSize = request.PageSize,
            CompanyId = request.CompanyId,
            Search = request.Search,
            CategoryId = request.CategoryId,
            Blocked = request.Blocked,
            WithoutPrice = request.WithoutPrice
        };

        var validationResult = await _findAllValidator.ValidateAsync(query, ct);

        if (!validationResult.IsValid)
        {
            _logger.LogWarning("Validação falhou ao buscar todos os produtos. Erros: {Errors}", validationResult.Errors);
            return BadRequest(new
            {
                status = 400,
                message = "Falha na validação dos parâmetros de paginação.",
                errors = validationResult.Errors.Select(e => e.ErrorMessage)
            });
        }

        var result = await _mediator.Send(query, ct);

        if (result.IsFailure)
        {
            return QueryFailure(result.Error);
        }

        return Ok(result.Value);
    }

    [HttpGet("barcode/{barcode}")]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProductByBarcode([FromRoute] string barcode, [FromQuery] int? companyId = null, CancellationToken ct = default)
    {
        _logger.LogInformation("Recebida a requisição para buscar o product com Código de Barras: {ProductBarcode}", barcode);
        
        var query = new FindProductByBarcodeQuery(barcode, companyId);

        var validationResult = await _findByBarcodeValidator.ValidateAsync(query, ct);

        if (!validationResult.IsValid)
        {
            _logger.LogWarning("Validação falhou ao buscar o produto: {Barcode}. Erros: {Errors}", barcode, validationResult.Errors);
            return BadRequest(new
            {
                status = 400,
                message = "Falha na validação do código de barras.",
                errors = validationResult.Errors.Select(e => e.ErrorMessage)
            });
        }

        var result = await _mediator.Send(query, ct);

        if (result.IsFailure)
        {
            return QueryFailure(result.Error);
        }

        return Ok(result.Value);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProductById([FromRoute] int id, [FromQuery] int? companyId = null, CancellationToken ct = default)
    {
        _logger.LogInformation("Recebida a requisição para buscar o product com Id: {ProductId}", id);

        var query = new FindProductQuery(id, companyId);

        var validationResult = await _findValidator.ValidateAsync(query, ct);

        if (!validationResult.IsValid)
        {
            _logger.LogWarning("Validação falhou ao buscar o produto: {Id}. Erros: {Errors}", id, validationResult.Errors);
            return BadRequest(new
            {
                status = 400,
                message = "Falha na validação do Id.",
                errors = validationResult.Errors.Select(e => e.ErrorMessage)
            });
        }

        var result = await _mediator.Send(query, ct);

        if (result.IsFailure)
        {
            return QueryFailure(result.Error);
        }

        return Ok(result.Value);
    }

    private ObjectResult QueryFailure(string error)
    {
        var status = error == CompanyPriceLookup.CompanyDisabled
            ? StatusCodes.Status400BadRequest
            : StatusCodes.Status404NotFound;

        return StatusCode(status, new
        {
            status,
            message = error
        });
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PutProduct([FromRoute] int id, UpdateProductRequest request, CancellationToken ct = default)
    {
        _logger.LogInformation("Recebida a requisição para atualizar o produto com Id: {ProductId}", id);

        var command = new UpdateProductCommand(id, request.Name, request.Type, request.Brand, request.Barcode);

        var validationResult = await _updateProductValidator.ValidateAsync(command, ct);

        if (!validationResult.IsValid)
        {
            _logger.LogWarning("Validação falhou ao atualizar o produto: {Id}. Erros: {Errors}", id, validationResult.Errors);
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

            _logger.LogWarning("Falha ao atualizar o produto: {Error}", result.Error);
            if (result.Error.Contains("já existe"))
            {
                return Conflict(new
                {
                    status = 409,
                    message = result.Error
                });
            }

            _logger.LogWarning("Falha ao atualizar o produto: {Error}", result.Error);
            return NotFound(new
            {
                status = 404,
                message = result.Error
            });
        }
        
        return Ok(result.Value);

    }

    [HttpPut("{id:int}/category")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PutProductCategory([FromRoute] int id, [FromBody] SetProductCategoryRequest request, CancellationToken ct = default)
        => CommandResult(await _mediator.Send(new SetProductCategoryCommand(id, request.CategoryId), ct));

    [HttpPut("{id:int}/markup")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PutProductMarkup([FromRoute] int id, [FromBody] SetProductMarkupRequest request, CancellationToken ct = default)
        => CommandResult(await _mediator.Send(new SetProductMarkupCommand(id, request.MarkupPercent), ct));

    /// <summary>Grava o estado completo de um tipo de bloqueio; pode ser repetido sem efeito.</summary>
    [HttpPut("{id:int}/blocks/{type}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PutProductBlock([FromRoute] int id, [FromRoute] ProductBlockType type,
        [FromBody] SetProductBlockRequest request, CancellationToken ct = default)
    {
        var command = new SetProductBlockCommand(id, type, request.AllCompanies, request.CompanyIds, request.Reason, request.UserId);

        var validationResult = await _blockValidator.ValidateAsync(command, ct);

        if (!validationResult.IsValid)
            return BadRequest(ErrorResponse.Validation(validationResult.Errors.Select(e => e.ErrorMessage)));

        return CommandResult(await _mediator.Send(command, ct));
    }

    private IActionResult CommandResult(Result result)
    {
        if (result.IsSuccess)
            return NoContent();

        var status = result.ErrorType switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        return StatusCode(status, new ErrorResponse(status, result.Error));
    }

    [HttpPatch("{id:int}/image")]
    [ProducesResponseType<ProductUpdateImageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PatchProductImage([FromRoute] int id, IFormFile file, CancellationToken ct = default)
    {
        _logger.LogInformation("Recebida a requisição para atualizar a imagem do produto com Id: {ProductId}", id);

        var command = new UpdateProductImageCommand(id, file.OpenReadStream(), file.FileName, file.ContentType);

        var validationResult = await _updateProductImageValidator.ValidateAsync(command, ct);

        if (!validationResult.IsValid)
        {
            _logger.LogWarning("Validação falhou ao atualizar a imagem do produto: {Id}. Erros: {Errors}", id, validationResult.Errors);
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
            _logger.LogWarning("Falha ao atualizar a imagem do produto: {Error}", result.Error);
            return NotFound(new
            {
                status = 404,
                message = result.Error
            });
        }

        return Ok(result.Value);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteById([FromRoute] int id, CancellationToken ct = default)
    {
        _logger.LogInformation("Recebida a requisição para deletar o produto com Id: {ProductId}", id);

        var command = new DeleteProductCommand(id);

        var validationResult = await _deleteValidator.ValidateAsync(command, ct);

        if (!validationResult.IsValid)
        {
            _logger.LogWarning("Validação falhou ao deletar o produto: {Id}. Erros: {Errors}", id, validationResult.Errors);
            return BadRequest(new
            {
                status = 400,
                message = "Falha na validação do Id.",
                errors = validationResult.Errors.Select(e => e.ErrorMessage)
            });
        }

        var result = await _mediator.Send(command, ct);

        if (result.IsFailure)
        {

            _logger.LogWarning("Falha ao deletar o produto: {Error}", result.Error);
            return NotFound(new
            {
                status = 404,
                message = result.Error
            });
        }

        _logger.LogInformation("Produto {ProductId} deletado com sucesso.", id);
        return NoContent();
    }

}
