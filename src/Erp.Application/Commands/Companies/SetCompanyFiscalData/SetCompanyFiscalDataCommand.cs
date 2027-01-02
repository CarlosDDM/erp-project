using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.ValueObjects;

namespace Erp.Application.Commands.Companies.SetCompanyFiscalData;

public sealed record SetCompanyFiscalDataCommand(
    int Id,
    string LegalName,
    string? StateRegistration,
    TaxRegime TaxRegime,
    AddressRequest Address) : IRequest<Result<CompanyResponse>>;
