using Erp.Domain.Common;
using Erp.Domain.Entities;

namespace Erp.Application.DTOs.Responses;

public sealed record UserCompanyResponse(int CompanyId, string CompanyName, int RoleId, string RoleName);

public sealed record UserResponse(
    int Id,
    string Name,
    string Login,
    bool IsDisabled,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    List<UserCompanyResponse> Companies
)
{
    public static UserResponse From(User user, IEnumerable<UserCompanyLink> links) => new(
        user.Id,
        user.Name,
        user.Login,
        user.IsDisabled,
        user.CreatedAt,
        user.UpdatedAt,
        links.Where(l => l.UserId == user.Id)
            .Select(l => new UserCompanyResponse(l.CompanyId, l.CompanyName, l.RoleId, l.RoleName))
            .ToList());
}
