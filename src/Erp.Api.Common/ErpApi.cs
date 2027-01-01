using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Middleware;
using Erp.Api.Responses;
using Erp.Api.Validators.Product;
using Erp.Application.Commands.Product.CreateProduct;
using Erp.Infra.Ioc;

namespace Erp.Api;

/// <summary>Montagem comum aos dois serviços: erros, respostas, validadores, regras e banco.</summary>
public static class ErpApi
{
    /// <param name="builder">A aplicação sendo montada.</param>
    /// <param name="integrations">Só o Gerencial recebe pedidos de fora; o PDV não registra nada disso.</param>
    public static void AddErpApi(this WebApplicationBuilder builder, bool integrations = false)
    {
        builder.Services.AddControllers()
            .ConfigureApiBehaviorOptions(options =>
                // Corpo ou parâmetro que nem chega a ser lido responde no mesmo formato dos demais erros.
                // A mensagem do ASP.NET vem em inglês e cita nomes internos dos campos.
                options.InvalidModelStateResponseFactory = _ => new BadRequestObjectResult(ErrorResponse.Validation(
                    ["Há um campo vazio ou com valor inválido. Confira os dados e tente de novo."])));

        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddProblemDetails();
        builder.Services.AddHealthChecks();

        builder.Services.AddMediatR(cfg =>
        {
            cfg.TypeEvaluator = type => integrations || type.Namespace != "Erp.Application.Integrations";
            cfg.RegisterServicesFromAssemblies(typeof(CreateProductCommand).Assembly);
        });

        builder.Services.AddValidatorsFromAssemblyContaining<CreateProductCommandValidator>();

        builder.Services.AddInfrastructure(builder.Configuration);
    }

    /// <param name="app">A aplicação já montada.</param>
    /// <param name="pathBase">Nome da aplicação no site, como "/pdv". Sem ele no endereço, responde igual.</param>
    /// <param name="documentName">Título da documentação da API, em desenvolvimento.</param>
    public static void UseErpApi(this WebApplication app, string pathBase, string documentName)
    {
        app.UseExceptionHandler();

        // No IIS o caminho já vem separado; aqui é para rodar fora dele. Precisa vir antes do roteamento.
        app.UsePathBase(pathBase);

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            // Endereço relativo, para funcionar com e sem o nome da aplicação na frente.
            app.UseSwaggerUI(opt => opt.SwaggerEndpoint("../openapi/v1.json", documentName));
        }

        app.UseHttpsRedirection();

        // As telas ficam em wwwroot depois de publicadas; no desenvolvimento quem as serve é o Angular.
        app.UseStaticFiles();

        app.UseRouting();
        app.UseAuthorization();

        app.MapControllers();

        // Diz só que o serviço está no ar: as telas de um perguntam antes de levar ao outro.
        app.MapHealthChecks("/api/status");

        // Um endereço errado da API continua 404; qualquer outro é uma tela do Angular e recebe o index.html.
        app.MapFallback("api/{**path}", () => Results.NotFound(new ErrorResponse(StatusCodes.Status404NotFound, "Endereço não encontrado.")));
        app.MapFallbackToFile("index.html", new StaticFileOptions
        {
            // Sem isto o navegador poderia manter a versão antiga das telas depois de uma atualização.
            OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache"
        });
    }
}
