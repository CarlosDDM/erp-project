using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Receipts.SaveReceipt;

/// <param name="Id">Nulo lança uma nota nova.</param>
/// <param name="Data">A nota inteira.</param>
public sealed record SaveReceiptCommand(int? Id, SaveReceiptRequest Data) : IRequest<Result<ReceiptResponse>>;
