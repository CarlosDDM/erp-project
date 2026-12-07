using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;
using SellingPriceEntity = Erp.Domain.Entities.SellingPrice;

namespace Erp.Application.Commands.SellingPrice.CreateSellingPrice;

public sealed class CreateSellingPriceHandler : IRequestHandler<CreateSellingPriceCommand, Result<SellingPriceResponse>>
{
    private readonly ISellingPriceRepository _repository;
    private readonly IProductRepository _productRepository;
    private readonly ICompanyRepository _companyRepository;
    private readonly ILogger<CreateSellingPriceHandler> _logger;

    public CreateSellingPriceHandler(
        ISellingPriceRepository repository,
        IProductRepository productRepository,
        ICompanyRepository companyRepository,
        ILogger<CreateSellingPriceHandler> logger)
    {
        _repository = repository;
        _productRepository = productRepository;
        _companyRepository = companyRepository;
        _logger = logger;
    }

    public async Task<Result<SellingPriceResponse>> Handle(CreateSellingPriceCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Handling CreateSellingPriceCommand para o Product: {ProductId}, CompanyId: {CompanyId}", command.ProductId, command.CompanyId);

        var product = await _productRepository.FirstOrDefaultAsync(command.ProductId, ct);

        if (product is null) 
        {
            _logger.LogWarning("O Product de Id: {ProductId}, não encontrado.", command.ProductId);
            return Result<SellingPriceResponse>.Fail("O Product não existe ou não encontrado.");
        }

        if (command.CompanyId.HasValue && command.CompanyId.Value > 0)
        {
            var company = await _companyRepository.FirstOrDefaultAsync(command.CompanyId.Value, ct);

            if (company is null)
            {
                _logger.LogWarning("A Company de Id: {CompanyId}, não encontrada.", command.CompanyId);
                return Result<SellingPriceResponse>.Fail("A Company não existe ou não encontrada.");
            }

            if (company.IsDisabled)
            {
                _logger.LogWarning("A Company de Id: {CompanyId}, está desabilitada.", command.CompanyId);
                return Result<SellingPriceResponse>.Fail("A Company está desabilitada.");
            }
        }

        var result = SellingPriceEntity.Create(command.ProductId, command.Price, command.CompanyId);

        if (result.IsFailure)
        {
            _logger.LogWarning("Não foi possivel criar SellingPrice: ${Error}", result.Error);
            return Result<SellingPriceResponse>.Fail(result.Error);
        }

        var sellingPrice = result.Value!;

        await _repository.AddAsync(sellingPrice, ct);
        _logger.LogInformation("SellingPrice criado com sucesso. Id: {Id}", sellingPrice.Id);

        return Result<SellingPriceResponse>.Ok(new SellingPriceResponse(
            Id: sellingPrice.Id,
            Price: sellingPrice.Price,
            CreatedAt: sellingPrice.CreatedAt,
            CompanyId: sellingPrice.CompanyId
            ));
    }
}
