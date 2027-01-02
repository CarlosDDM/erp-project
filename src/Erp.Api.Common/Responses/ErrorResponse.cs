using System.Text.Json.Serialization;

namespace Erp.Api.Common.Responses;

/// <summary>Formato único dos erros da API.</summary>
/// <param name="Status">O mesmo código HTTP da resposta.</param>
/// <param name="Message">Mensagem que pode ser mostrada ao usuário.</param>
/// <param name="Errors">Detalhes de cada campo inválido, só em falhas de validação.</param>
/// <param name="TraceId">Código para localizar um erro inesperado nos logs.</param>
public sealed record ErrorResponse(
    int Status,
    string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IEnumerable<string>? Errors = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? TraceId = null)
{
    public static ErrorResponse Validation(IEnumerable<string> errors)
        => new(StatusCodes.Status400BadRequest, "Falha na validação dos dados.", errors);
}
