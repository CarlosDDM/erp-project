using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Middleware;
using Erp.Api.Responses;
using Erp.Api.Validators.Product;
using Erp.Application.Commands.Product.CreateProduct;
using Erp.Infra.Ioc;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
        // Corpo ou parâmetro que nem chega a ser lido responde no mesmo formato dos demais erros.
        // A mensagem do ASP.NET vem em inglês e cita nomes internos dos campos.
        options.InvalidModelStateResponseFactory = _ => new BadRequestObjectResult(ErrorResponse.Validation(
            ["Há um campo vazio ou com valor inválido. Confira os dados e tente de novo."])));

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddMediatR(cfg => 
    cfg.RegisterServicesFromAssemblies(typeof(CreateProductCommand).Assembly));

builder.Services.AddValidatorsFromAssemblyContaining<CreateProductCommandValidator>();

builder.Services.AddInfrastructure(builder.Configuration);

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(opt =>
    {
        opt.SwaggerEndpoint("/openapi/v1.json", "Erp.Api v1");
    });
}

app.UseHttpsRedirection();

// As telas ficam em wwwroot depois de publicadas; no desenvolvimento quem as serve é o Angular.
app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();

// Um endereço errado da API continua 404; qualquer outro é uma tela do Angular e recebe o index.html.
app.MapFallback("api/{**path}", () => Results.NotFound(new ErrorResponse(StatusCodes.Status404NotFound, "Endereço não encontrado.")));
app.MapFallbackToFile("index.html", new StaticFileOptions
{
    // Sem isto o navegador poderia manter a versão antiga das telas depois de uma atualização.
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache"
});

app.Run();
