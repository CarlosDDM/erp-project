using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Requests;

public sealed record SetCompanyFiscalDataRequest(
    string LegalName,
    string? StateRegistration,
    TaxRegime TaxRegime,
    AddressRequest Address
);
