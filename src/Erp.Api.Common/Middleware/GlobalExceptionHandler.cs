using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Erp.Api.Common.Responses;

namespace Erp.Api.Common.Middleware;

/// <summary>Registra o erro inesperado no log e devolve uma mensagem sem detalhes internos.</summary>
internal sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        // O cliente desistiu da requisição: não há a quem responder nem erro a registrar.
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            return true;
        }

        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        // Requisição malformada, como um corpo maior que o permitido.
        if (exception is BadHttpRequestException badRequest)
        {
            _logger.LogWarning(exception, "Requisição inválida. TraceId: {TraceId}", traceId);
            context.Response.StatusCode = badRequest.StatusCode;
            await context.Response.WriteAsJsonAsync(new ErrorResponse(badRequest.StatusCode, "Requisição inválida.", TraceId: traceId), ct);
            return true;
        }

        _logger.LogError(exception, "Erro inesperado em {Method} {Path}. TraceId: {TraceId}",
            context.Request.Method, context.Request.Path, traceId);

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(
            new ErrorResponse(StatusCodes.Status500InternalServerError, "Ocorreu um erro inesperado. Tente novamente.", TraceId: traceId), ct);

        return true;
    }
}
