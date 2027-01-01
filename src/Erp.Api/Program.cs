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
        options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(ErrorResponse.Validation(
            context.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage))));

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

app.UseAuthorization();

app.MapControllers();

app.Run();
