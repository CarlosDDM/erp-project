using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Products.Packagings.SetSaleMultiple;

/// <summary>Nulo ou um: vendido de um em um.</summary>
public sealed record SetSaleMultipleCommand(int ProductId, int? Multiple) : IRequest<Result>;
