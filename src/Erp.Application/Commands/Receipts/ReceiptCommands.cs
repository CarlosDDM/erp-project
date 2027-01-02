using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Receipts;

/// <param name="Id">Nulo lança uma nota nova.</param>
/// <param name="Data">A nota inteira.</param>
public sealed record SaveReceiptCommand(int? Id, SaveReceiptRequest Data) : IRequest<Result<ReceiptResponse>>;

public sealed record SendReceiptCommand(int Id, int UserId, uint Version) : IRequest<Result<ReceiptResponse>>;

public sealed record RecountReceiptCommand(int Id, int UserId, uint Version) : IRequest<Result<ReceiptResponse>>;

public sealed record ResolveDifferenceCommand(int Id, ResolveDifferenceRequest Data) : IRequest<Result<ReceiptResponse>>;

public sealed record CompleteReceiptCommand(int Id, int UserId, uint Version) : IRequest<Result<ReceiptResponse>>;

public sealed record CancelReceiptCommand(int Id, int UserId, string Reason) : IRequest<Result<ReceiptResponse>>;

public sealed record ReverseReceiptCommand(int Id, int UserId, string Reason) : IRequest<Result<ReceiptResponse>>;
