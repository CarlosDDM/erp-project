using Microsoft.AspNetCore.DataProtection;
using Erp.Application.Integrations;
using Erp.Application.Interfaces;

namespace Erp.Api.Integrations;

public static class IntegrationsSetup
{
    /// <summary>
    /// Entrada de pedidos de fora e o processamento deles. As chaves que cifram os segredos ficam fora da pasta da
    /// aplicação, para sobreviver a uma publicação nova (veja docs/integracoes.md).
    /// </summary>
    public static void AddIntegrations(this WebApplicationBuilder builder)
    {
        var path = builder.Configuration["Integrations:KeysPath"];

        if (string.IsNullOrWhiteSpace(path))
            path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Erp",
                "chaves-integracao");

        builder.Services.AddDataProtection()
            // Sem nome fixo, mudar a pasta da aplicação tornaria os segredos ilegíveis.
            .SetApplicationName("Erp.Integracoes")
            .PersistKeysToFileSystem(new DirectoryInfo(path));

        builder.Services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
        builder.Services.AddSingleton<InboundSignal>();
        builder.Services.AddSingleton<IInboundSignal>(sp => sp.GetRequiredService<InboundSignal>());
        builder.Services.AddSingleton<ChannelLimiter>();
        builder.Services.AddScoped<ChannelKeyFilter>();
        builder.Services.AddScoped<InboundReceiver>();
        builder.Services.AddScoped<InboundProcessor>();

        if (builder.Configuration.GetValue("Integrations:Worker", true))
            builder.Services.AddHostedService<InboundWorker>();
    }
}
