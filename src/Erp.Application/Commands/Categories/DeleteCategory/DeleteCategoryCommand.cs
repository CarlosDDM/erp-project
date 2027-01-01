using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Categories.DeleteCategory;

public sealed record DeleteCategoryCommand(int Id) : IRequest<Result>;
