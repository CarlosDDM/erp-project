namespace Erp.Domain.ReadModels;

/// <summary>Vínculo de um usuário com os nomes da empresa e do perfil, para leitura.</summary>
public sealed record UserCompanyLink(int UserId, int CompanyId, string CompanyName, int RoleId, string RoleName);
