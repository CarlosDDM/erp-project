using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Suppliers.EnableSupplier;

public sealed record EnableSupplierCommand(int Id) : IRequest<Result>;
