using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Responses;

// O que o serviço de conferência entrega. Nada aqui pode dizer o que a nota espera: sem quantidade esperada,
// preço, custo, diferença, nem sinal de que um produto está ou não na nota. Um teste percorre estes tipos.

public sealed record CountingNoteResponse(int Id, string SupplierName, string Number, DateOnly? ArrivedOn,
    DateTime? SentAt, bool Recount, string? StartedBy);

/// <summary>O que já foi contado de um produto, ou de um código que o cadastro não conhece.</summary>
public sealed record CountedItemResponse(
    int? ProductId,
    string? Code,
    string Name,
    ProductType? Type,
    decimal Counted,
    decimal Damaged,
    string? Note,
    DateTime LastReadAt,
    string? LastPackagingName,
    int LastPackageUnits,
    decimal LastUnits);

public sealed record CountingResponse(int Id, string SupplierName, string Number, int Round,
    List<CountedItemResponse> Items);

/// <summary>Produto por quilo não soma sozinho: a tela pede o peso.</summary>
public sealed record CountingReadResponse(CountedItemResponse Item, bool NeedsWeight);

public sealed record CountingPackagingResponse(int Id, string Name, int Units);

public sealed record CountingProductResponse(int Id, string Name, string? Brand, string? Barcode, ProductType Type,
    List<CountingPackagingResponse> Packagings);
