using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Categories.UpdateCategory;

public sealed record UpdateCategoryCommand(int Id, string Name, int? ParentCategoryId, decimal? MarkupPercent = null) : IRequest<Result<CategoryResponse>>;
