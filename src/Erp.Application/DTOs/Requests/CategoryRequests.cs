namespace Erp.Application.DTOs.Requests;

/// <summary>Sem ParentCategoryId cria um departamento; dentro de um departamento, uma seção; dentro da seção, uma categoria.</summary>
public sealed record SaveCategoryRequest(string Name, int? ParentCategoryId = null, decimal? MarkupPercent = null);

/// <summary>Aceita departamento, seção ou categoria; nulo deixa o produto sem classificação.</summary>
public sealed record SetProductCategoryRequest(int? CategoryId);
