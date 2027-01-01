namespace Erp.Application.DTOs.Requests;

/// <summary>Datas no fuso da loja, com o último dia incluído. CategoryId aceita departamento, seção ou categoria.</summary>
public record SalesReportFilter
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public int? CompanyId { get; init; }
    public int? UserId { get; init; }
    public int? ProductId { get; init; }
    public int? CategoryId { get; init; }
    public string? Brand { get; init; }
}
