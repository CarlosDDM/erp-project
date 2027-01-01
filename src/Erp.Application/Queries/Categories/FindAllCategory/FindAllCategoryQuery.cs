using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Categories.FindAllCategory;

public sealed record FindAllCategoryQuery : IRequest<Result<List<CategoryTreeResponse>>>;
