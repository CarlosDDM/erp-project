using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Products.Packagings.SetPackagingPrice;

/// <summary>Preço nulo volta a calcular pelas unidades. Sem loja, vale para todas.</summary>
public sealed record SetPackagingPriceCommand(int ProductId, int Id, decimal? Price, int? CompanyId) : IRequest<Result>;
