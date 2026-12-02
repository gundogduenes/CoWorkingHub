using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Data;

public static class QueryExtensions
{
    // Memberships that have not ended, in companies that are not closed
    public static IQueryable<CompanyMembership> ActiveMembership(this IQueryable<CompanyMembership> memberships)
    {
        return memberships.Where(m => m.EndedAt == null && m.Company.ClosedAt == null);
    }

    // User ids of the company's current admins (they get the company notifications)
    public static IQueryable<Guid> AdminIds(this IQueryable<CompanyMembership> memberships, Guid companyId)
    {
        return memberships
            .Where(m => m.CompanyId == companyId && m.EndedAt == null && m.Role == CompanyRole.Admin)
            .Select(m => m.UserId);
    }
}
