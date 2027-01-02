using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Helpers;

namespace Erp.Infra.Data.Repositories;

public sealed class CashSessionRepository : ICashSessionRepository
{
    private readonly ErpDbContext _context;

    public CashSessionRepository(ErpDbContext context)
    {
        _context = context;
    }

    public void Add(CashSession session)
    {
        _context.CashSessions.Add(session);
    }

    public async Task<CashSession?> FindForUpdateAsync(int id, CancellationToken ct = default)
    {
        return await _context.CashSessions
            .Include(s => s.Movements)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<CashSession?> FindOpenForUpdateAsync(int userId, CancellationToken ct = default)
    {
        return await _context.CashSessions
            .Include(s => s.Movements)
            .FirstOrDefaultAsync(s => s.UserId == userId && s.Status == CashSessionStatus.Open, ct);
    }

    public async Task<int?> FindOpenIdAsync(int userId, CancellationToken ct = default)
    {
        return await _context.CashSessions
            .Where(s => s.UserId == userId && s.Status == CashSessionStatus.Open)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<Dictionary<OrderPaymentMethod, decimal>> SumSalesAsync(int sessionId, CancellationToken ct = default)
    {
        // Sem filtro de status: a venda cancelada continua contando, e o estorno sai como movimentação.
        return await (
            from order in _context.Orders.AsNoTracking()
            join payment in _context.Set<OrderPayment>().AsNoTracking() on order.Id equals payment.OrderId
            where order.CashSessionId == sessionId
            group payment.Amount by payment.PaymentMethod into totals
            select new { Method = totals.Key, Total = totals.Sum() })
            .ToDictionaryAsync(t => t.Method, t => t.Total, ct);
    }

    public async Task<CashSessionDetail?> FindDetailAsync(int id, CancellationToken ct = default)
    {
        var session = await Summaries(_context.CashSessions.AsNoTracking().Where(s => s.Id == id))
            .FirstOrDefaultAsync(ct);

        if (session is null)
            return null;

        var movements = await (
            from movement in _context.Set<CashMovement>().AsNoTracking()
            join user in _context.Users on movement.UserId equals user.Id
            where movement.CashSessionId == id
            orderby movement.CreatedAt, movement.Id
            select new CashMovementDetail(movement.Id, user.Id, user.Name, movement.Type, movement.PaymentMethod,
                movement.Amount, movement.OrderId, movement.DevolutionId, movement.Reason, movement.CreatedAt))
            .ToListAsync(ct);

        // Só existe conferência depois do fechamento.
        var closings = await _context.Set<CashClosing>()
            .AsNoTracking()
            .Where(c => c.CashSessionId == id)
            .OrderBy(c => c.Id)
            .Select(c => new CashClosingDetail(c.PaymentMethod, c.Expected, c.Counted))
            .ToListAsync(ct);

        return new CashSessionDetail(session, movements, closings);
    }

    public async Task<PagedResult<CashSessionSummary>> ListAllAsync(int pageNumber, int pageSize, int? companyId = null,
        int? userId = null, CashSessionStatus? status = null, DateTime? from = null, DateTime? to = null,
        CancellationToken ct = default)
    {
        var sessions = _context.CashSessions.AsNoTracking();

        if (companyId is not null)
            sessions = sessions.Where(s => s.CompanyId == companyId);

        if (userId is not null)
            sessions = sessions.Where(s => s.UserId == userId);

        if (status is not null)
            sessions = sessions.Where(s => s.Status == status);

        if (from is not null)
            sessions = sessions.Where(s => s.OpenedAt >= from);

        if (to is not null)
            sessions = sessions.Where(s => s.OpenedAt <= to);

        return await PaginationHelper.CreatePaginationResponseAsync(Summaries(sessions), pageNumber, pageSize, ct);
    }

    private IQueryable<CashSessionSummary> Summaries(IQueryable<CashSession> sessions) =>
        from session in sessions
        join company in _context.Companies on session.CompanyId equals company.Id
        join user in _context.Users on session.UserId equals user.Id
        join closer in _context.Users on session.ClosedByUserId equals (int?)closer.Id into closers
        from closer in closers.DefaultIfEmpty()
        orderby session.OpenedAt descending, session.Id descending
        select new CashSessionSummary(session.Id, company.Id, company.Name, user.Id, user.Name, session.OpeningAmount,
            session.Status, session.OpenedAt, session.UpdatedAt, session.ClosedAt, session.ClosedByUserId,
            closer == null ? null : closer.Name, session.ClosingNote,
            // Com o caixa aberto não há conferência: a contagem continua cega.
            // Sem nenhum par esperado e contado não há diferença, o que é diferente de diferença zero.
            session.Status == CashSessionStatus.Closed
                && _context.Set<CashClosing>().Any(c => c.CashSessionId == session.Id
                    && c.Expected != null && c.Counted != null)
                ? _context.Set<CashClosing>().Where(c => c.CashSessionId == session.Id)
                    .Sum(c => c.Counted - c.Expected)
                : null,
            session.OpeningKnown, session.CountsOnClose);
}
