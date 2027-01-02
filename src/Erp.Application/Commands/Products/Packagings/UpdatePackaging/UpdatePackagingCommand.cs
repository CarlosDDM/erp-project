using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Products.Packagings.UpdatePackaging;

public sealed record UpdatePackagingCommand(int ProductId, int Id, string Name, int Units, string? Barcode, bool IsActive)
    : IRequest<Result>;
