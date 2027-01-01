using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Categories.CreateCategory;

public sealed record CreateCategoryCommand(string Name, int? ParentId, decimal? MarkupPercent = null) : IRequest<Result<CategoryResponse>>;
