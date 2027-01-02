using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Products.SetProductMarkup;

public sealed record SetProductMarkupCommand(int ProductId, decimal? MarkupPercent) : IRequest<Result>;
