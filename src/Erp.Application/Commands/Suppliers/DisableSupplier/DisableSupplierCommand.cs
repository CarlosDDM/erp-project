using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Suppliers.DisableSupplier;

public sealed record DisableSupplierCommand(int Id) : IRequest<Result>;
