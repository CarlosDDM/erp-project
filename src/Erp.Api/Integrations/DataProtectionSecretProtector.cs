using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Erp.Application.Interfaces;

namespace Erp.Api.Integrations;

internal sealed class DataProtectionSecretProtector : ISecretProtector
{
    private readonly IDataProtector _protector;
    private readonly ILogger<DataProtectionSecretProtector> _logger;

    public DataProtectionSecretProtector(IDataProtectionProvider provider, ILogger<DataProtectionSecretProtector> logger)
    {
        _protector = provider.CreateProtector("Erp.Integracoes.SegredoDoWebhook.v1");
        _logger = logger;
    }

    public string Protect(string secret) => _protector.Protect(secret);

    public string? Unprotect(string protectedSecret)
    {
        try
        {
            return _protector.Unprotect(protectedSecret);
        }
        catch (CryptographicException ex)
        {
            _logger.LogError(ex, "Não foi possível ler o segredo de um webhook. Confira a pasta das chaves de integração.");
            return null;
        }
    }
}
