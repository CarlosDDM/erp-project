using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.ValueObjects;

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
    public string? LegalName { get; private set; }
    public string? StateRegistration { get; private set; }
    public TaxRegime? TaxRegime { get; private set; }
    public Address? Address { get; private set; }

    private readonly List<UserCompany> _userCompanies = [];
    private readonly List<Stock> _stocks = [];

    public IReadOnlyCollection<UserCompany> UserCompanies => _userCompanies.AsReadOnly();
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

        if (type == CompanyType.Matriz && parentCompanyId is not null)
            return Result<Company>.Fail("Matriz não pode possuir uma empresa matriz vinculada.");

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

        if (type == CompanyType.Matriz && parentCompanyId is not null)
            return Result.Fail("Matriz não pode possuir uma empresa matriz vinculada.");

        UpdateCompany(name, type, cnpj, parentCompanyId);

        return Result.Ok();
    }

    public static Result ValidateParent(Company? parent)
    {
        if (parent is null)
            return Result.Fail("Empresa matriz não encontrada.", ErrorType.NotFound);

        if (parent.Type != CompanyType.Matriz)
            return Result.Fail("A empresa vinculada deve ser uma matriz.");

        if (parent.IsDisabled)
            return Result.Fail("A empresa matriz está inativa.");

        return Result.Ok();
    }

    public Result SetFiscalData(string legalName, string? stateRegistration, TaxRegime taxRegime, Address address)
    {
        if (string.IsNullOrWhiteSpace(legalName) || legalName.Length > 150)
            return Result.Fail("A razão social deve ter entre 1 e 150 caracteres.");

        if (stateRegistration is not null && stateRegistration != "ISENTO"
            && (stateRegistration.Length is < 1 or > 14 || !stateRegistration.All(char.IsAsciiDigit)))
            return Result.Fail("A inscrição estadual deve ter até 14 dígitos ou ser \"ISENTO\".");

        if (!Enum.IsDefined(taxRegime))
            return Result.Fail("Regime tributário inválido.");

        if (address is null)
            return Result.Fail("O endereço é obrigatório.");

        this.LegalName = legalName;
        this.StateRegistration = stateRegistration;
        this.TaxRegime = taxRegime;
        this.Address = address;
        this.UpdatedAt = DateTime.UtcNow;

        return Result.Ok();
    }

    public Result EnableCompany()
    {
        if (!this.IsDisabled)
            return Result.Fail("A loja já está ativa.");

        this.IsDisabled = false;
        this.UpdatedAt = DateTime.UtcNow;

        return Result.Ok();
    }

    public Result DisableCompany()
    {
        if (this.IsDisabled)
            return Result.Fail("A loja já está inativa.");

        this.IsDisabled = true;
        this.UpdatedAt = DateTime.UtcNow;

        return Result.Ok();
    }
}
