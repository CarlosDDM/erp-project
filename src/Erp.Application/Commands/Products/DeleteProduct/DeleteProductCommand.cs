using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Products.DeleteProduct;

public sealed record DeleteProductCommand(int Id) : IRequest<Result>;
