namespace Erp.Domain.Entities;

public sealed class Role
{
    public int Id { get; private set; }
    public string Type { get; private set; } = string.Empty;

    private readonly List<UserCompany> _userCompanies = [];

    public IReadOnlyCollection<UserCompany> UserCompanies => _userCompanies.AsReadOnly();

    private Role() { }
}
