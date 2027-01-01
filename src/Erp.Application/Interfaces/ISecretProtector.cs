namespace Erp.Application.Interfaces;

/// <summary>Cifra um segredo que precisa ser recuperado depois.</summary>
public interface ISecretProtector
{
    string Protect(string secret);

    /// <summary>Nulo quando as chaves de proteção mudaram ou sumiram: o segredo precisa ser informado de novo.</summary>
    string? Unprotect(string protectedSecret);
}
