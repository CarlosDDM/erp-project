// Serviço de Conferência: a contagem cega da mercadoria que chegou. Não depende do Gerencial e não expõe preço,
// custo, quantidade da nota nem cadastro.
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.FileProviders;
using Erp.Api.Common;

var builder = WebApplication.CreateBuilder(args);

// Banco e S3 são os do Gerencial: o appsettings.json dele é ligado no .csproj. Entra com a menor
// prioridade, para variáveis de ambiente e segredos continuarem valendo.
builder.Configuration.Sources.Insert(0, new JsonConfigurationSource
{
    FileProvider = new PhysicalFileProvider(AppContext.BaseDirectory),
    Path = "appsettings.json",
    Optional = true
});

builder.AddErpApi(sharedControllers: false);

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseErpApi("Erp Conferência v1");

app.Run();
