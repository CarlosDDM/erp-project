// Serviço Gerencial: vendas, catálogo, estoque, gestão e cadastros. A venda no caixa é do Erp.Pdv.Api.
using Erp.Api;

var builder = WebApplication.CreateBuilder(args);

builder.AddErpApi();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseErpApi("/gerencial", "Erp Gerencial v1");

app.Run();
