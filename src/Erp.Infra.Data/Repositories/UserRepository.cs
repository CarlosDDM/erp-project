using Microsoft.EntityFrameworkCore;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Helpers;

namespace Erp.Infra.Data.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly ErpDbContext _context;

    public UserRepository(ErpDbContext context)
    {
        _context = context;
    }

    public void Add(User user)
    {
        _context.Users.Add(user);
    }

    public async Task<User?> FirstOrDefaultAsync(int id, CancellationToken ct = default)
    {
        return await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public async Task<User?> FindForUpdateAsync(int id, CancellationToken ct = default)
    {
        return await _context.Users
            .Include(u => u.UserCompanies)
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public async Task<bool> LoginExistsAsync(string login, int? ignoreUserId = null, CancellationToken ct = default)
    {
        return await _context.Users
            .AnyAsync(u => u.Login == login && (ignoreUserId == null || u.Id != ignoreUserId), ct);
    }

    public async Task<PagedResult<User>> ListAllAsync(int pageNumber, int pageSize, int? companyId = null, bool includeDisabled = false, CancellationToken ct = default)
    {
        var query = _context.Users.AsNoTracking();

        if (companyId is not null)
            query = query.Where(u => u.UserCompanies.Any(uc => uc.CompanyId == companyId));

        if (!includeDisabled)
            query = query.Where(u => !u.IsDisabled);

        return await PaginationHelper.CreatePaginationResponseAsync(
            query.OrderBy(u => u.Name).ThenBy(u => u.Id), pageNumber, pageSize, ct);
    }

    public async Task<List<UserCompanyLink>> ListLinksAsync(IReadOnlyCollection<int> userIds, CancellationToken ct = default)
    {
        var links =
            from link in _context.UserCompanies.AsNoTracking()
            join company in _context.Companies on link.CompanyId equals company.Id
            join role in _context.Roles on link.RoleId equals role.Id
            where userIds.Contains(link.UserId)
            orderby link.UserId, company.Name, company.Id
            select new UserCompanyLink(link.UserId, company.Id, company.Name, role.Id, role.Type);

        return await links.ToListAsync(ct);
    }
}
