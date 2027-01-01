// Serviço do PDV: a venda, o caixa do operador e o que a tela dele lê. Não depende do Gerencial.
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.FileProviders;
using Erp.Api;

var builder = WebApplication.CreateBuilder(args);

// Banco e S3 são os do Gerencial: o appsettings.json dele é ligado no .csproj. Entra com a menor
// prioridade, para variáveis de ambiente e segredos continuarem valendo.
builder.Configuration.Sources.Insert(0, new JsonConfigurationSource
{
    FileProvider = new PhysicalFileProvider(AppContext.BaseDirectory),
    Path = "appsettings.json",
    Optional = true
});

builder.AddErpApi();

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseErpApi("/pdv", "Erp PDV v1");

app.Run();
