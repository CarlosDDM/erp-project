using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Products.Packagings.DeletePackaging;

/// <summary>Apaga a embalagem que nunca foi usada; a usada é só desativada.</summary>
public sealed record DeletePackagingCommand(int ProductId, int Id) : IRequest<Result>;
