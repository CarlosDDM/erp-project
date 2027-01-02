using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Products.SetProductCategory;

public sealed record SetProductCategoryCommand(int ProductId, int? CategoryId) : IRequest<Result>;
