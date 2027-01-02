using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Middleware;
using Erp.Api.Common.Responses;
using Erp.Api.Common.Validators.Products;
using Erp.Application.Commands.Products.CreateProduct;
using Erp.Infra.Ioc;

namespace Erp.Api.Common;

/// <summary>Montagem comum aos dois serviços: erros, respostas, validadores, regras e banco.</summary>
public static class ErpApi
{
    /// <param name="builder">A aplicação sendo montada.</param>
    /// <param name="integrations">Só o Gerencial recebe pedidos de fora; o PDV não registra nada disso.</param>
    /// <param name="sharedControllers">A conferência não leva as rotas comuns, como devoluções.</param>
    public static void AddErpApi(this WebApplicationBuilder builder, bool integrations = false,
        bool sharedControllers = true)
    {
        builder.Services.AddControllers()
            .ConfigureApplicationPartManager(parts =>
            {
                if (sharedControllers)
                    return;

                foreach (var part in parts.ApplicationParts
                             .Where(p => p.Name == typeof(ErpApi).Assembly.GetName().Name).ToList())
                    parts.ApplicationParts.Remove(part);
            })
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
    /// <param name="documentName">Título da documentação da API, em desenvolvimento.</param>
    public static void UseErpApi(this WebApplication app, string documentName)
    {
        app.UseExceptionHandler();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            // Endereço relativo, para funcionar também atrás de um proxy que acrescente um caminho.
            app.UseSwaggerUI(opt => opt.SwaggerEndpoint("../openapi/v1.json", documentName));
        }

        app.UseHttpsRedirection();

        // As telas ficam em wwwroot depois de publicadas; no desenvolvimento quem as serve é o Angular.
        app.UseStaticFiles();

        app.UseRouting();
        app.UseAuthorization();

        app.MapControllers();

        // Diz só que o serviço está no ar, para conferir uma publicação ou um monitoramento.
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
