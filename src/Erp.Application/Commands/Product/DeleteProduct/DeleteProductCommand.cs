using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Product.DeleteProduct;

public sealed record DeleteProductCommand(int Id) : IRequest<Result>;
