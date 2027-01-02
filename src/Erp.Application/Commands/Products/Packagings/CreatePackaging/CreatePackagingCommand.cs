using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Products.Packagings.CreatePackaging;

/// <summary>Price e CompanyId são opcionais: sem preço próprio, vale unidades vezes o preço da unidade.</summary>
public sealed record CreatePackagingCommand(int ProductId, string Name, int Units, string? Barcode, decimal? Price,
    int? CompanyId) : IRequest<Result<int>>;
