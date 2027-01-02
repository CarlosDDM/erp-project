using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Domain.Common;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Integrations;

public sealed record ListInboundQuery : PagedRequest, IRequest<Result<PaginationResponse<InboundSummary>>>
{
    public int? CompanyId { get; init; }
    public int? ChannelId { get; init; }
    public InboundOrderStatus? Status { get; init; }

    /// <summary>Com erro, esperando aprovação ou precisando de conferência.</summary>
    public bool OnlyProblems { get; init; }

    public string? Search { get; init; }
}

public sealed record FindInboundQuery(int Id) : IRequest<Result<InboundDetailResponse>>;

public sealed record FindInboundPayloadQuery(int Id) : IRequest<Result<InboundPayloadResponse>>;

public enum InboundAction { Reprocess, Approve, Reject, Review }

public sealed record InboundActionRequest(int UserId, string? Reason = null);

public sealed record InboundActionCommand(int Id, InboundAction Action, int UserId, string? Reason)
    : IRequest<Result<InboundDetailResponse>>;

internal static class InboundRules
{
    public static Result<T> NotFound<T>(int id)
        => Result<T>.Fail($"Pedido recebido {id} não encontrado.", ErrorType.NotFound);
}

public sealed class ListInboundHandler : IRequestHandler<ListInboundQuery, Result<PaginationResponse<InboundSummary>>>
{
    private readonly IInboundOrderRepository _repository;

    public ListInboundHandler(IInboundOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<PaginationResponse<InboundSummary>>> Handle(ListInboundQuery query, CancellationToken ct)
    {
        var page = await _repository.ListAsync(query.Page, query.PageSize,
            new InboundFilter(query.CompanyId, query.ChannelId, query.Status, query.OnlyProblems, query.Search), ct);

        return Result<PaginationResponse<InboundSummary>>.Ok(
            new PaginationResponse<InboundSummary>(page.Items.ToList(), page.Page, page.PageSize, page.TotalCount));
    }
}

public sealed class FindInboundHandler : IRequestHandler<FindInboundQuery, Result<InboundDetailResponse>>
{
    private readonly IInboundOrderRepository _repository;

    public FindInboundHandler(IInboundOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<InboundDetailResponse>> Handle(FindInboundQuery query, CancellationToken ct)
    {
        var detail = await _repository.FindDetailAsync(query.Id, ct);

        return detail is null
            ? InboundRules.NotFound<InboundDetailResponse>(query.Id)
            : Result<InboundDetailResponse>.Ok(InboundDetailResponse.From(detail));
    }
}

public sealed class FindInboundPayloadHandler : IRequestHandler<FindInboundPayloadQuery, Result<InboundPayloadResponse>>
{
    private readonly IInboundOrderRepository _repository;

    public FindInboundPayloadHandler(IInboundOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<InboundPayloadResponse>> Handle(FindInboundPayloadQuery query, CancellationToken ct)
    {
        var payload = await _repository.FindPayloadAsync(query.Id, ct);

        return payload is null
            ? InboundRules.NotFound<InboundPayloadResponse>(query.Id)
            : Result<InboundPayloadResponse>.Ok(new InboundPayloadResponse(payload));
    }
}

public sealed class InboundActionHandler : IRequestHandler<InboundActionCommand, Result<InboundDetailResponse>>
{
    private readonly IInboundOrderRepository _repository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IInboundSignal _signal;

    public InboundActionHandler(IInboundOrderRepository repository, IUserRepository userRepository, IUnitOfWork unitOfWork,
        IInboundSignal signal)
    {
        _repository = repository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _signal = signal;
    }

    public async Task<Result<InboundDetailResponse>> Handle(InboundActionCommand command, CancellationToken ct)
    {
        var order = await _repository.FindForUpdateAsync(command.Id, ct);

        if (order is null)
            return InboundRules.NotFound<InboundDetailResponse>(command.Id);

        var user = await _userRepository.FirstOrDefaultAsync(command.UserId, ct);

        if (user is null || user.IsDisabled)
            return Fail(Result.Fail("Informe um operador ativo."));

        // Um erro temporário pode acontecer já com a venda feita, como ao cancelar: descartar esconderia a venda.
        if (command.Action == InboundAction.Reject && await _repository.FindSaleIdAsync(order.Id, ct) is int saleId)
            return Fail(Result.Fail($"Este pedido já é a venda {saleId}. Para desistir dele, cancele a venda.",
                ErrorType.Conflict));

        var now = DateTime.UtcNow;
        var done = command.Action switch
        {
            InboundAction.Reprocess => order.Reprocess(now),
            InboundAction.Approve => order.Approve(user.Name, now),
            InboundAction.Reject => order.Reject(user.Name, command.Reason ?? string.Empty, now),
            _ => order.Review(user.Name, now)
        };

        if (done.IsFailure)
            return Fail(done);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _signal.Wake();

        var detail = await _repository.FindDetailAsync(order.Id, ct);

        return Result<InboundDetailResponse>.Ok(InboundDetailResponse.From(detail!));
    }

    private static Result<InboundDetailResponse> Fail(Result result)
        => Result<InboundDetailResponse>.Fail(result.Error, result.ErrorType);
}
