using Erp.Domain.Entities;

namespace Erp.Application.DTOs.Responses;

public sealed record RoleResponse(int Id, string Type)
{
    public static RoleResponse From(Role role) => new(role.Id, role.Type);
}
