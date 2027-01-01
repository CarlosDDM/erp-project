// Serviço Gerencial: vendas, catálogo, estoque, gestão e cadastros. A venda no caixa é do Erp.Pdv.Api.
using Erp.Api;
using Erp.Api.Integrations;

var builder = WebApplication.CreateBuilder(args);

builder.AddErpApi(integrations: true);
builder.AddIntegrations();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseErpApi("/gerencial", "Erp Gerencial v1");
app.MapWooCommerceWebhook();

app.Run();
