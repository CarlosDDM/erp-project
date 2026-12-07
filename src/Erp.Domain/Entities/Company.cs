using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

public sealed class Company
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Cnpj { get; private set; }
    public int? ParentCompanyId { get; private set; }
    public CompanyType Type { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public bool IsDisabled { get; private set; }

    private readonly List<User> _users = [];
    private readonly List<Stock> _stocks = [];

    public IReadOnlyCollection<User> Users => _users.AsReadOnly();
    public IReadOnlyCollection<Stock> Stocks => _stocks.AsReadOnly();

    private Company() { }

    private Company (string name, CompanyType type, string? cnpj = null, int? parentCompanyId = null)
    {
        this.Name = name;
        this.Cnpj = cnpj;
        this.Type = type;
        this.ParentCompanyId = parentCompanyId;
        this.CreatedAt = DateTime.UtcNow;
    }

    private Company UpdateCompany(string name, CompanyType type, string? cnpj = null, int? parentCompanyId = null)
    {
        this.Name = name;
        this.Cnpj = cnpj;
        this.Type = type;
        this.ParentCompanyId = parentCompanyId;
        this.UpdatedAt = DateTime.UtcNow;
        return this;
    }

    public static Result<Company> Create(string name, CompanyType type, string? cnpj = null, int? parentCompanyId = null) 
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            return Result<Company>.Fail("Nome não pode ser vazio, ou ele não pode maior que 100 caracteres.");

        if (!Enum.IsDefined<CompanyType>(type))
            return Result<Company>.Fail("Tipo de empresa inválido.");

        if (cnpj is not null && cnpj.Length > 14)
            return Result<Company>.Fail("CNPJ inválido.");

        if (type == CompanyType.Filial && parentCompanyId is null)
            return Result<Company>.Fail("Filial deve possuir uma empresa matriz vinculada.");

        if (parentCompanyId is not null && parentCompanyId <= 0)
            return Result<Company>.Fail("Id inválido.");

        return Result<Company>.Ok(new Company(name, type, cnpj, parentCompanyId));
    }

    public Result Update(string name, CompanyType type, string? cnpj = null, int? parentCompanyId = null) 
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            return Result<Company>.Fail("Nome não pode ser vazio, ou ele não pode maior que 100 caracteres.");

        if (!Enum.IsDefined<CompanyType>(type))
            return Result<Company>.Fail("Tipo de empresa inválido.");

        if (cnpj is not null && cnpj.Length > 14)
            return Result<Company>.Fail("CNPJ inválido.");

        if (type == CompanyType.Filial && parentCompanyId is null)
            return Result.Fail("Filial deve possuir uma empresa matriz vinculada.");

        if (parentCompanyId is not null && parentCompanyId <= 0)
            return Result<Company>.Fail("Id inválido.");

        if (this.Id > 0 && parentCompanyId == this.Id)
            return Result.Fail("A empresa não pode ser matriz de si mesma.");

        UpdateCompany(name, type, cnpj, parentCompanyId);

        return Result.Ok();
    }

    public Result DisableCompany()
    {
        if (this.IsDisabled)
            return Result.Fail("Company já desabilitada.");

        this.IsDisabled = true;
        this.UpdatedAt = DateTime.UtcNow;

        return Result.Ok();
    }
}
