namespace Erp.Application.Interfaces;

public interface IBrazilianUtils
{
    bool Cnpj(string cnpj);

    /// <summary>Remove máscara (. / -) e espaços e converte para maiúsculas.</summary>
    string NormalizeCnpj(string cnpj);
}
