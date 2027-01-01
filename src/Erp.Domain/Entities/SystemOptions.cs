namespace Erp.Domain.Entities;

/// <summary>
/// Opções do sistema. Há uma linha geral, que vale para todas as lojas, e uma exceção por loja; o campo nulo
/// herda: a loja da geral, e a geral do padrão.
/// </summary>
public sealed class SystemOptions
{
    public int Id { get; private set; }

    /// <summary>Loja da exceção; nulo na linha geral.</summary>
    public int? CompanyId { get; private set; }

    /// <summary>Verdadeiro só na linha geral, para o banco aceitar uma única.</summary>
    public bool IsGeneral { get; private set; }

    /// <summary>Pedir o dinheiro da gaveta ao abrir o caixa.</summary>
    public bool? AskOpeningCash { get; private set; }

    /// <summary>Contar o dinheiro ao fechar o caixa.</summary>
    public bool? CountCashOnClose { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    private SystemOptions() { }

    /// <param name="companyId">Nulo cria a linha geral.</param>
    public SystemOptions(int? companyId)
    {
        this.CompanyId = companyId;
        this.IsGeneral = companyId is null;
        this.UpdatedAt = DateTime.UtcNow;
    }

    public void Set(bool? askOpeningCash, bool? countCashOnClose)
    {
        this.AskOpeningCash = askOpeningCash;
        this.CountCashOnClose = countCashOnClose;
        this.UpdatedAt = DateTime.UtcNow;
    }
}
