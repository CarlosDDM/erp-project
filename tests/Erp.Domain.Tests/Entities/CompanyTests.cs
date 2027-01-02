using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.ValueObjects;

namespace Erp.Domain.Tests.Entities;

public sealed class CompanyTests
{
    private const string name = "A casa do teste";

    private static Company CriarCompanyValido()
    {
        var result = Company.Create(name, CompanyType.Matriz);

        var company = result.Value!;
        return company;
    }

    [Fact]
    public void Create_ComapnyComDadosValidos_DeveRetornarSucessoEPerssistir()
    {
        var start = DateTime.UtcNow;

        var result = Company.Create(name, CompanyType.Matriz);

        var finished = DateTime.UtcNow;

        Assert.True(result.IsSuccess);

        var company = result.Value!;

        Assert.Equal(name, company.Name);
        Assert.Equal(CompanyType.Matriz, company.Type);
        Assert.Null(company.Cnpj);
        Assert.Null(company.ParentCompanyId);

        Assert.InRange(company.CreatedAt, start, finished);
    }

    [Fact]
    public void Create_CompanyComNomeMuitoGrande_DeveFalharERetornarError()
    {
        var result = Company.Create(new string('a', 101), CompanyType.Matriz);

        Assert.True(result.IsFailure);

        Assert.Equal("Nome não pode ser vazio, ou ele não pode maior que 100 caracteres.", result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_CompanyComNomeVazio_DeveFalharERetornarError(string name)
    {
        var result = Company.Create(name, CompanyType.Matriz);

        Assert.True(result.IsFailure);

        Assert.Equal("Nome não pode ser vazio, ou ele não pode maior que 100 caracteres.", result.Error);
    }

    [Fact]
    public void Create_CompanyComTypeNaoExistente_DeveFalharERetornarFalha()
    {
        var result = Company.Create(name, (CompanyType)999);

        Assert.True(result.IsFailure);

        Assert.Equal("Tipo de empresa inválido.", result.Error);
    }

    [Fact]
    public void Create_NomeComExatamente100Caracteres_DeveRetornarSucesso()
    {
        var result = Company.Create(new string('a', 100), CompanyType.Matriz);

        Assert.True(result.IsSuccess);
        Assert.Equal(100, result.Value!.Name.Length);
    }

    [Fact]
    public void Create_CnpjComMaisDe14Caracteres_DeveFalharERetornarError()
    {
        var result = Company.Create(name, CompanyType.Matriz, new string('1', 15));

        Assert.True(result.IsFailure);
        Assert.Equal("CNPJ inválido.", result.Error);
    }

    [Fact]
    public void Create_CnpjComExatamente14Caracteres_DeveRetornarSucessoEPersistir()
    {
        var cnpj = new string('1', 14);

        var result = Company.Create(name, CompanyType.Matriz, cnpj);

        Assert.True(result.IsSuccess);
        Assert.Equal(cnpj, result.Value!.Cnpj);
    }

    [Fact]
    public void Create_ParentCompanyIdValido_DeveRetornarSucessoEPersistir()
    {
        var parentCompanyId = 1;

        var result = Company.Create(name, CompanyType.Filial, parentCompanyId: parentCompanyId);

        Assert.True(result.IsSuccess);
        Assert.Equal(parentCompanyId, result.Value!.ParentCompanyId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_ParentCompanyIdInvalido_DeveFalharERetornarError(int parentCompanyId)
    {
        var result = Company.Create(name, CompanyType.Matriz, parentCompanyId: parentCompanyId);

        Assert.True(result.IsFailure);
        Assert.Equal("Id inválido.", result.Error);
    }

    [Fact]
    public void Create_CompanyValida_UpdatedAtDeveIniciarNulo()
    {
        var company = CriarCompanyValido();

        Assert.Null(company.UpdatedAt);
    }

    [Fact]
    public void Create_CompanyValida_UserCompaniesEStocksDevemIniciarVazios()
    {
        var company = CriarCompanyValido();

        Assert.Empty(company.UserCompanies);
        Assert.Empty(company.Stocks);
    }


    [Fact]
    public void Update_DadosValidos_DeveAtualizarCamposEDefinirUpdatedAt()
    {
        var company = CriarCompanyValido();
        var createdAt = company.CreatedAt;
        var parentCompanyId = 1;
        var cnpj = new string('2', 14);
        var start = DateTime.UtcNow;

        var result = company.Update("Novo nome", CompanyType.Filial, cnpj, parentCompanyId);

        var finished = DateTime.UtcNow;

        Assert.True(result.IsSuccess);
        Assert.Equal("Novo nome", company.Name);
        Assert.Equal(CompanyType.Filial, company.Type);
        Assert.Equal(cnpj, company.Cnpj);
        Assert.Equal(parentCompanyId, company.ParentCompanyId);
        Assert.NotNull(company.UpdatedAt);
        Assert.InRange(company.UpdatedAt!.Value, start, finished);
        Assert.Equal(createdAt, company.CreatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Update_NomeVazio_DeveFalharERetornarError(string novoNome)
    {
        var company = CriarCompanyValido();

        var result = company.Update(novoNome, CompanyType.Matriz);

        Assert.True(result.IsFailure);
        Assert.Equal("Nome não pode ser vazio, ou ele não pode maior que 100 caracteres.", result.Error);
    }

    [Fact]
    public void Update_NomeMuitoGrande_DeveFalharERetornarError()
    {
        var company = CriarCompanyValido();

        var result = company.Update(new string('a', 101), CompanyType.Matriz);

        Assert.True(result.IsFailure);
        Assert.Equal("Nome não pode ser vazio, ou ele não pode maior que 100 caracteres.", result.Error);
    }

    [Fact]
    public void Update_NomeComExatamente100Caracteres_DeveRetornarSucesso()
    {
        var company = CriarCompanyValido();

        var result = company.Update(new string('a', 100), CompanyType.Matriz);

        Assert.True(result.IsSuccess);
        Assert.Equal(100, company.Name.Length);
    }

    [Fact]
    public void Update_TypeNaoExistente_DeveFalharERetornarError()
    {
        var company = CriarCompanyValido();

        var result = company.Update(name, (CompanyType)999);

        Assert.True(result.IsFailure);
        Assert.Equal("Tipo de empresa inválido.", result.Error);
    }

    [Fact]
    public void Update_CnpjComMaisDe14Caracteres_DeveFalharERetornarError()
    {
        var company = CriarCompanyValido();

        var result = company.Update(name, CompanyType.Matriz, new string('1', 15));

        Assert.True(result.IsFailure);
        Assert.Equal("CNPJ inválido.", result.Error);
    }

    [Fact]
    public void Update_SemCnpjEParentCompanyId_DeveLimparValoresAnteriores()
    {
        var company = Company.Create(name, CompanyType.Filial, new string('1', 14), 1).Value!;

        var result = company.Update(name, CompanyType.Matriz);

        Assert.True(result.IsSuccess);
        Assert.Null(company.Cnpj);
        Assert.Null(company.ParentCompanyId);
    }

    [Fact]
    public void Update_DadosInvalidos_NaoDeveAlterarEstadoDaEntidade()
    {
        var company = CriarCompanyValido();

        var result = company.Update(new string('a', 101), CompanyType.Matriz, new string('1', 14), 1);

        Assert.True(result.IsFailure);
        Assert.Equal(name, company.Name);
        Assert.Null(company.Cnpj);
        Assert.Null(company.ParentCompanyId);
        Assert.Null(company.UpdatedAt);
    }

    [Fact]
    public void DisableCompany_ComIsDisabledFalse_DeveDesabilitarCompany()
    {
        var company = CriarCompanyValido();

        var result = company.DisableCompany();

        Assert.True(result.IsSuccess);
        Assert.True(company.IsDisabled);
        Assert.NotNull(company.UpdatedAt);
    }

    [Fact]
    public void DisableCompany_ComIsDisabledTrue_DeveRetornarError()
    {
        var company = CriarCompanyValido();
        company.DisableCompany();

        var result = company.DisableCompany();

        Assert.True(result.IsFailure);
        Assert.Equal("A loja já está inativa.", result.Error);
    }

    [Fact]
    public void Create_FilialComParentCompanyIdValido_DeveRetornarSucessoEPersistir()
    {
        var parentCompanyId = 1;

        var result = Company.Create(name, CompanyType.Filial, parentCompanyId: parentCompanyId);

        Assert.True(result.IsSuccess);
        Assert.Equal(CompanyType.Filial, result.Value!.Type);
        Assert.Equal(parentCompanyId, result.Value.ParentCompanyId);
    }

    [Fact]
    public void Create_FilialSemParentCompanyId_DeveFalharERetornarError()
    {
        var result = Company.Create(name, CompanyType.Filial);

        Assert.True(result.IsFailure);
        Assert.Equal("Filial deve possuir uma empresa matriz vinculada.", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_FilialComParentCompanyIdInvalido_DeveFalharERetornarError(int parentCompanyId)
    {
        var result = Company.Create(name, CompanyType.Filial, parentCompanyId: parentCompanyId);

        Assert.True(result.IsFailure);
        Assert.Equal("Id inválido.", result.Error);
    }

    [Fact]
    public void Update_ParaFilialSemParentCompanyId_DeveFalharENaoAlterarEstado()
    {
        var company = CriarCompanyValido();

        var result = company.Update("Filial Centro", CompanyType.Filial);

        Assert.True(result.IsFailure);
        Assert.Equal("Filial deve possuir uma empresa matriz vinculada.", result.Error);
        Assert.Equal(name, company.Name);
        Assert.Equal(CompanyType.Matriz, company.Type);
        Assert.Null(company.ParentCompanyId);
        Assert.Null(company.UpdatedAt);
    }

    [Fact]
    public void Update_ParaFilialComParentCompanyIdValido_DeveRetornarSucesso()
    {
        var company = CriarCompanyValido();

        var result = company.Update("Filial Centro", CompanyType.Filial, parentCompanyId: 2);

        Assert.True(result.IsSuccess);
        Assert.Equal("Filial Centro", company.Name);
        Assert.Equal(CompanyType.Filial, company.Type);
        Assert.Equal(2, company.ParentCompanyId);
        Assert.NotNull(company.UpdatedAt);
    }

    [Fact]
    public void Create_MatrizComParentCompanyId_DeveFalharERetornarError()
    {
        var result = Company.Create(name, CompanyType.Matriz, parentCompanyId: 1);

        Assert.True(result.IsFailure);
        Assert.Equal("Matriz não pode possuir uma empresa matriz vinculada.", result.Error);
    }

    [Fact]
    public void Update_MatrizComParentCompanyId_DeveFalharENaoAlterarEstado()
    {
        var company = CriarCompanyValido();

        var result = company.Update("Novo nome", CompanyType.Matriz, parentCompanyId: 1);

        Assert.True(result.IsFailure);
        Assert.Equal("Matriz não pode possuir uma empresa matriz vinculada.", result.Error);
        Assert.Equal(name, company.Name);
        Assert.Null(company.ParentCompanyId);
        Assert.Null(company.UpdatedAt);
    }

    [Fact]
    public void ValidateParent_MatrizAtiva_DeveRetornarSucesso()
    {
        var result = Company.ValidateParent(CriarCompanyValido());

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateParent_Nulo_DeveRetornarError()
    {
        var result = Company.ValidateParent(null);

        Assert.True(result.IsFailure);
        Assert.Equal("Empresa matriz não encontrada.", result.Error);
    }

    [Fact]
    public void ValidateParent_Filial_DeveRetornarError()
    {
        var filial = Company.Create(name, CompanyType.Filial, parentCompanyId: 1).Value!;

        var result = Company.ValidateParent(filial);

        Assert.True(result.IsFailure);
        Assert.Equal("A empresa vinculada deve ser uma matriz.", result.Error);
    }

    [Fact]
    public void ValidateParent_MatrizDesabilitada_DeveRetornarError()
    {
        var matriz = CriarCompanyValido();
        matriz.DisableCompany();

        var result = Company.ValidateParent(matriz);

        Assert.True(result.IsFailure);
        Assert.Equal("A empresa matriz está inativa.", result.Error);
    }

    private static Address CriarEndereco()
        => Address.Create("Rua A", "10", null, "Centro", "São Paulo", "3550308", "SP", "01001000").Value!;

    private static void AssertSemDadosFiscais(Company company)
    {
        Assert.Null(company.LegalName);
        Assert.Null(company.StateRegistration);
        Assert.Null(company.TaxRegime);
        Assert.Null(company.Address);
        Assert.Null(company.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("ISENTO")]
    [InlineData("1")]
    [InlineData("12345678901234")]
    public void SetFiscalData_DadosValidos_DevePersistirEDefinirUpdatedAt(string? stateRegistration)
    {
        var company = CriarCompanyValido();
        var address = CriarEndereco();
        var legalName = new string('a', 150);

        var result = company.SetFiscalData(legalName, stateRegistration, TaxRegime.Mei, address);

        Assert.True(result.IsSuccess);
        Assert.Equal(legalName, company.LegalName);
        Assert.Equal(stateRegistration, company.StateRegistration);
        Assert.Equal(TaxRegime.Mei, company.TaxRegime);
        Assert.Equal(address, company.Address);
        Assert.NotNull(company.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void SetFiscalData_RazaoSocialVazia_DeveFalharENaoAlterarEstado(string? legalName)
    {
        var company = CriarCompanyValido();

        var result = company.SetFiscalData(legalName!, null, TaxRegime.RegimeNormal, CriarEndereco());

        Assert.True(result.IsFailure);
        Assert.Equal("A razão social deve ter entre 1 e 150 caracteres.", result.Error);
        AssertSemDadosFiscais(company);
    }

    [Fact]
    public void SetFiscalData_RazaoSocialMuitoGrande_DeveFalharENaoAlterarEstado()
    {
        var company = CriarCompanyValido();

        var result = company.SetFiscalData(new string('a', 151), null, TaxRegime.RegimeNormal, CriarEndereco());

        Assert.True(result.IsFailure);
        Assert.Equal("A razão social deve ter entre 1 e 150 caracteres.", result.Error);
        AssertSemDadosFiscais(company);
    }

    [Theory]
    [InlineData("")]
    [InlineData("123456789012345")]
    [InlineData("12.345")]
    [InlineData("isento")]
    [InlineData("١٢٣")]
    public void SetFiscalData_InscricaoEstadualInvalida_DeveFalharENaoAlterarEstado(string stateRegistration)
    {
        var company = CriarCompanyValido();

        var result = company.SetFiscalData("Razão", stateRegistration, TaxRegime.RegimeNormal, CriarEndereco());

        Assert.True(result.IsFailure);
        Assert.Equal("A inscrição estadual deve ter até 14 dígitos ou ser \"ISENTO\".", result.Error);
        AssertSemDadosFiscais(company);
    }

    [Fact]
    public void SetFiscalData_RegimeInvalido_DeveFalharENaoAlterarEstado()
    {
        var company = CriarCompanyValido();

        var result = company.SetFiscalData("Razão", null, (TaxRegime)999, CriarEndereco());

        Assert.True(result.IsFailure);
        Assert.Equal("Regime tributário inválido.", result.Error);
        AssertSemDadosFiscais(company);
    }

    [Fact]
    public void SetFiscalData_EnderecoNulo_DeveFalharENaoAlterarEstado()
    {
        var company = CriarCompanyValido();

        var result = company.SetFiscalData("Razão", null, TaxRegime.RegimeNormal, null!);

        Assert.True(result.IsFailure);
        Assert.Equal("O endereço é obrigatório.", result.Error);
        AssertSemDadosFiscais(company);
    }

    [Fact]
    public void EnableCompany_ComCompanyDesabilitada_DeveHabilitarCompany()
    {
        var company = CriarCompanyValido();
        company.DisableCompany();

        var result = company.EnableCompany();

        Assert.True(result.IsSuccess);
        Assert.False(company.IsDisabled);
        Assert.NotNull(company.UpdatedAt);
    }

    [Fact]
    public void EnableCompany_ComCompanyHabilitada_DeveRetornarError()
    {
        var result = CriarCompanyValido().EnableCompany();

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void ValidateParent_Nulo_DeveRetornarNotFound()
    {
        var result = Company.ValidateParent(null);

        Assert.Equal(Erp.Domain.Common.ErrorType.NotFound, result.ErrorType);
    }
}