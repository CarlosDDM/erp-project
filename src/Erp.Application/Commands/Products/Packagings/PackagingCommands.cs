using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Products.Packagings;

/// <summary>Nulo ou um: vendido de um em um.</summary>
public sealed record SetSaleMultipleCommand(int ProductId, int? Multiple) : IRequest<Result>;

/// <summary>Price e CompanyId são opcionais: sem preço próprio, vale unidades vezes o preço da unidade.</summary>
public sealed record CreatePackagingCommand(int ProductId, string Name, int Units, string? Barcode, decimal? Price,
    int? CompanyId) : IRequest<Result<int>>;

public sealed record UpdatePackagingCommand(int ProductId, int Id, string Name, int Units, string? Barcode, bool IsActive)
    : IRequest<Result>;

/// <summary>Preço nulo volta a calcular pelas unidades. Sem loja, vale para todas.</summary>
public sealed record SetPackagingPriceCommand(int ProductId, int Id, decimal? Price, int? CompanyId) : IRequest<Result>;

/// <summary>Apaga a embalagem que nunca foi usada; a usada é só desativada.</summary>
public sealed record DeletePackagingCommand(int ProductId, int Id) : IRequest<Result>;
