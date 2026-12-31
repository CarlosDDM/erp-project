using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Suppliers.FindAllSupplier;

public sealed class FindAllSupplierHandler : IRequestHandler<FindAllSupplierQuery, Result<PaginationResponse<SupplierResponse>>>
{
    private readonly ISupplierRepository _repository;
    private readonly IBrazilianUtils _brazilianUtils;
    private readonly ILogger<FindAllSupplierHandler> _logger;

    public FindAllSupplierHandler(
        ISupplierRepository repository,
        IBrazilianUtils brazilianUtils,
        ILogger<FindAllSupplierHandler> logger)
    {
        _repository = repository;
        _brazilianUtils = brazilianUtils;
        _logger = logger;
    }

    public async Task<Result<PaginationResponse<SupplierResponse>>> Handle(FindAllSupplierQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Listando fornecedores. Página: {PageNumber}, Tamanho da página: {PageSize}", query.Page, query.PageSize);

        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();

        // Permite buscar o CNPJ digitado com máscara.
        var cnpjSearch = search is null ? null : _brazilianUtils.NormalizeCnpj(search);

        if (string.IsNullOrEmpty(cnpjSearch))
            cnpjSearch = null;

        var result = await _repository.ListAllAsync(
            query.Page, query.PageSize, search, cnpjSearch, query.IncludeDisabled, ct);

        var items = result.Items.Select(SupplierResponse.From).ToList();

        return Result<PaginationResponse<SupplierResponse>>.Ok(
            new PaginationResponse<SupplierResponse>(items, result.Page, result.PageSize, result.TotalCount));
    }
}
