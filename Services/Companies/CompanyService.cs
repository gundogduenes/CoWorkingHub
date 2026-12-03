using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Notifications;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.ViewModels.Companies;
using CoWorkingHub.ViewModels.CompanyPanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Companies;

public class CompanyService(AppDbContext db, INotificationService notificationService) : ICompanyService
{
    private const string NotFound = "Member not found.";
    private const string LastAdmin = "A company needs at least one admin.";
    private const int PageSize = 20;

    public async Task<MyCompanyViewModel> GetMineAsync(Guid userId)
    {
        var now = DateTime.UtcNow;
        var membership = await ActiveMemberships()
            .Include(m => m.Company)
            .FirstOrDefaultAsync(m => m.UserId == userId);

        var email = await db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstAsync();
        var model = new MyCompanyViewModel
        {
            HasCompany = membership is not null,
            CompanyName = membership?.Company.Name,
            Role = membership?.Role,
            MonthlySpendingLimit = membership?.MonthlySpendingLimit,
            JoinedAt = membership is null ? null : TurkeyTime.ToLocal(membership.StartedAt),
            PendingInvitationCount = await db.Invitations.CountAsync(i => i.Email == email
                && i.Status == InvitationStatus.Pending && i.ExpiresAt > now && i.Company.ClosedAt == null)
        };

        if (membership is null)
        {
            model.BlockedReason = await GetBlockedReasonAsync(userId);
        }
        model.CanAddCompany = membership is null && model.BlockedReason is null;
        return model;
    }

    public async Task<ServiceResult> CreateAsync(Guid userId, CompanyFormViewModel model)
    {
        var blockedReason = await GetBlockedReasonAsync(userId);
        if (blockedReason is not null)
        {
            return ServiceResult.Fail(blockedReason);
        }

        if (await ActiveMemberships().AnyAsync(m => m.UserId == userId))
        {
            return ServiceResult.Fail("You are already in a company.");
        }

        if (await IsTaxNumberUsedAsync(model.TaxNumber, null))
        {
            return ServiceResult.Fail("A company with this tax number is already registered.");
        }

        var company = new Company { Name = model.Name.Trim(), TaxNumber = model.TaxNumber };
        db.Companies.Add(company);
        db.CompanyMemberships.Add(new CompanyMembership { Company = company, UserId = userId, Role = CompanyRole.Admin });

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> LeaveAsync(Guid userId)
    {
        var membership = await ActiveMemberships().FirstOrDefaultAsync(m => m.UserId == userId);
        if (membership is null)
        {
            return ServiceResult.Fail("You are not in a company.");
        }

        if (membership.Role == CompanyRole.Admin && await IsLastAdminAsync(membership.CompanyId))
        {
            return ServiceResult.Fail("You are the only admin. Make another member admin or close the company first.");
        }

        membership.EndedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<(Guid Id, string Name)?> GetAdminCompanyAsync(Guid userId)
    {
        var company = await ActiveMemberships()
            .Where(m => m.UserId == userId && m.Role == CompanyRole.Admin)
            .Select(m => new { m.CompanyId, m.Company.Name })
            .FirstOrDefaultAsync();

        return company is null ? null : (company.CompanyId, company.Name);
    }

    public async Task<CompanyDashboardViewModel?> GetDashboardAsync(Guid companyId, Guid? venueId)
    {
        var now = DateTime.UtcNow;
        var today = TurkeyTime.Today;
        var model = await db.Companies
            .Where(c => c.Id == companyId)
            .Select(c => new CompanyDashboardViewModel
            {
                Name = c.Name,
                MemberCount = c.Memberships.Count(m => m.EndedAt == null),
                PendingInvitationCount = c.Invitations.Count(i => i.Status == InvitationStatus.Pending && i.ExpiresAt > now),
                CreatedAt = c.CreatedAt
            })
            .FirstOrDefaultAsync();
        if (model is null)
        {
            return null;
        }

        var subscriptions = await db.Subscriptions
            .AsNoTracking()
            .Include(s => s.Venue)
            .Include(s => s.Package)
            .Include(s => s.DeskAllocations).ThenInclude(a => a.Space).ThenInclude(d => d.Zone)
            .Where(s => s.CompanyId == companyId && s.StartDate <= today && s.EndDate >= today
                && SubscriptionStatuses.Running.Contains(s.Status))
            .OrderByDescending(s => s.DeskCount)
            .ThenByDescending(s => s.CreatedAt)
            .ToListAsync();
        model.PackageCount = subscriptions.Count;

        // Same rule as the spending page: bookings made this month
        var thisMonth = TurkeyTime.StartOfMonth(today);
        var monthFrom = TurkeyTime.ToUtc(thisMonth, 0);
        var monthTo = TurkeyTime.ToUtc(thisMonth.AddMonths(1), 0);
        var monthBookings = await db.Bookings
            .Where(b => b.CompanyId == companyId && b.PaidByCompany && b.CreatedAt >= monthFrom && b.CreatedAt < monthTo)
            .Select(b => new { b.VenueId, Amount = b.ChargedAmount - b.RefundedAmount })
            .ToListAsync();

        var openCheckIns = await db.CheckIns
            .Where(c => c.CompanyId == companyId && c.CheckedOutAt == null)
            .Select(c => new { c.VenueId, c.SubscriptionId })
            .ToListAsync();

        // Venues of the company: a package, bookings this month or someone inside now
        var venueIds = subscriptions.Select(s => s.VenueId)
            .Concat(monthBookings.Select(b => b.VenueId))
            .Concat(openCheckIns.Select(c => c.VenueId))
            .Distinct()
            .ToList();
        var venues = await db.Venues
            .Where(v => venueIds.Contains(v.Id))
            .OrderBy(v => v.Name)
            .Select(v => new { v.Id, v.Name, v.PhotoUrls })
            .ToListAsync();

        foreach (var venue in venues)
        {
            var venueSubscriptions = subscriptions.Where(s => s.VenueId == venue.Id).ToList();
            var subscriptionIds = venueSubscriptions.Select(s => s.Id).ToList();
            var item = new CompanyDashboardVenueViewModel
            {
                VenueId = venue.Id,
                Name = venue.Name,
                PhotoUrl = venue.PhotoUrls.FirstOrDefault(),
                DeskTotal = venueSubscriptions.Sum(s => s.DeskCount),
                SpentThisMonth = monthBookings.Where(b => b.VenueId == venue.Id).Sum(b => b.Amount),
                InsideCount = openCheckIns.Count(c => c.VenueId == venue.Id)
            };

            // Desks in use = members checked in with the package
            var checkedIn = openCheckIns.Count(c => c.SubscriptionId != null && subscriptionIds.Contains(c.SubscriptionId.Value));
            item.DesksInUse = Math.Min(checkedIn, item.DeskTotal);

            // A company has one active package per venue
            var subscription = venueSubscriptions.FirstOrDefault();
            if (subscription is not null)
            {
                item.PackageName = subscription.PackageName;
                item.Color = subscription.Package.Color;
                item.EndDate = subscription.EndDate;
                item.AutoRenew = subscription.AutoRenew;
                var desks = subscription.DeskAllocations
                    .Where(a => a.StartDate <= today && a.EndDate >= today && a.Space.Type == SpaceType.Desk)
                    .Select(a => a.Space)
                    .DistinctBy(d => d.Id)
                    .ToList();
                item.Desks = DeskRanges.Format(desks);
            }

            // Private offices of the package
            item.Offices = venueSubscriptions
                .SelectMany(s => s.DeskAllocations)
                .Where(a => a.StartDate <= today && a.EndDate >= today && a.Space.Type == SpaceType.PrivateOffice)
                .Select(a => a.Space)
                .DistinctBy(d => d.Id)
                .OrderBy(d => d.PositionIndex)
                .Select(d => d.Name)
                .ToList();

            // Meeting room hours of the current subscription month
            foreach (var venueSubscription in venueSubscriptions)
            {
                var hours = venueSubscription.MeetingRoomHoursPerMonth;
                if (hours == 0)
                {
                    continue;
                }

                var (monthStart, monthEnd) = SubscriptionMonth.Get(venueSubscription.StartDate, today);
                var from = TurkeyTime.ToUtc(monthStart, 0);
                var to = TurkeyTime.ToUtc(monthEnd, 0);
                var used = await db.Bookings
                    .Where(b => b.SubscriptionId == venueSubscription.Id && b.Status != BookingStatus.Cancelled
                        && b.Space.Type == SpaceType.MeetingRoom && b.StartAt >= from && b.StartAt < to)
                    .SumAsync(b => b.CoveredHours);

                item.RoomHoursTotal += hours;
                item.RoomHoursLeft += Math.Max(0, hours - used);
            }

            model.Venues.Add(item);
        }

        // An unknown venue in the link shows all venues
        model.Selected = model.Venues.FirstOrDefault(v => v.VenueId == venueId);
        var selectedId = model.Selected?.VenueId;
        var shown = model.Selected is null ? model.Venues : new List<CompanyDashboardVenueViewModel> { model.Selected };

        model.BannerPhotoUrl = model.Selected is not null
            ? model.Selected.PhotoUrl
            : subscriptions.FirstOrDefault()?.Venue.PhotoUrls.FirstOrDefault();
        model.SpentThisMonth = shown.Sum(v => v.SpentThisMonth);
        model.RoomHoursTotal = shown.Sum(v => v.RoomHoursTotal);
        model.RoomHoursLeft = shown.Sum(v => v.RoomHoursLeft);
        model.DeskTotal = shown.Sum(v => v.DeskTotal);
        model.DesksInUse = shown.Sum(v => v.DesksInUse);

        // Lists and the chart follow the venue switch
        var companyBookings = db.Bookings.Where(b => b.CompanyId == companyId && b.PaidByCompany);
        var companyCheckIns = db.CheckIns.Where(c => c.CompanyId == companyId && c.CheckedOutAt == null);
        if (selectedId is not null)
        {
            companyBookings = companyBookings.Where(b => b.VenueId == selectedId);
            companyCheckIns = companyCheckIns.Where(c => c.VenueId == selectedId);
        }

        model.RecentBookings = await companyBookings
            .Where(b => b.Status != BookingStatus.Cancelled)
            .OrderByDescending(b => b.CreatedAt)
            .Take(5)
            .Select(b => new CompanyRecentBookingViewModel
            {
                MemberName = b.User.FirstName + " " + b.User.LastName,
                SpaceName = b.Space.Name,
                VenueName = b.Venue.Name,
                StartTime = b.StartAt,
                EndTime = b.EndAt,
                Amount = b.ChargedAmount - b.RefundedAmount,
                CoveredHours = b.CoveredHours
            })
            .ToListAsync();

        // Next bookings of the members, paid by the company
        model.UpcomingBookings = await companyBookings
            .Where(b => b.Status == BookingStatus.Confirmed && b.EndAt > now)
            .OrderBy(b => b.StartAt)
            .Take(5)
            .Select(b => new CompanyRecentBookingViewModel
            {
                MemberName = b.User.FirstName + " " + b.User.LastName,
                SpaceName = b.Space.Name,
                VenueName = b.Venue.Name,
                StartTime = b.StartAt,
                EndTime = b.EndAt,
                Amount = b.ChargedAmount - b.RefundedAmount,
                CoveredHours = b.CoveredHours
            })
            .ToListAsync();

        foreach (var booking in model.RecentBookings.Concat(model.UpcomingBookings))
        {
            booking.StartTime = TurkeyTime.ToLocal(booking.StartTime);
            booking.EndTime = TurkeyTime.ToLocal(booking.EndTime);
        }

        // Members at a venue right now
        model.CheckedInCount = await companyCheckIns.CountAsync();
        model.CheckedIn = await companyCheckIns
            .OrderByDescending(c => c.CheckedInAt)
            .Take(5)
            .Select(c => new CompanyCheckedInViewModel
            {
                MemberName = c.User.FirstName + " " + c.User.LastName,
                VenueName = c.Venue.Name,
                CheckedInAt = c.CheckedInAt,
                OnBreak = c.BreakStartedAt != null
            })
            .ToListAsync();

        foreach (var checkIn in model.CheckedIn)
        {
            checkIn.CheckedInAt = TurkeyTime.ToLocal(checkIn.CheckedInAt);
        }

        // Chart: spending of the last 6 months, same rule as above
        var chartStart = thisMonth.AddMonths(-5);
        var chartFrom = TurkeyTime.ToUtc(chartStart, 0);
        var chartBookings = await companyBookings
            .Where(b => b.CreatedAt >= chartFrom && b.CreatedAt < monthTo)
            .Select(b => new { b.CreatedAt, Amount = b.ChargedAmount - b.RefundedAmount })
            .ToListAsync();

        for (var i = 0; i < 6; i++)
        {
            var month = chartStart.AddMonths(i);
            model.ChartLabels.Add(month.ToString("MMM"));
            model.ChartSpending.Add(chartBookings
                .Where(b => TurkeyTime.ToLocal(b.CreatedAt).Year == month.Year && TurkeyTime.ToLocal(b.CreatedAt).Month == month.Month)
                .Sum(b => b.Amount));
        }

        return model;
    }

    public async Task<CompanyMembersViewModel> GetMembersAsync(Guid userId, Guid companyId, int page)
    {
        // Same rule as the spending page: bookings made this month
        var today = TurkeyTime.Today;
        var thisMonth = TurkeyTime.StartOfMonth(today);
        var from = TurkeyTime.ToUtc(thisMonth, 0);
        var to = TurkeyTime.ToUtc(thisMonth.AddMonths(1), 0);

        var companyMembers = ActiveMemberships().Where(m => m.CompanyId == companyId);
        var totalCount = await companyMembers.CountAsync();
        var adminCount = await companyMembers.CountAsync(m => m.Role == CompanyRole.Admin);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var members = await companyMembers
            .OrderBy(m => m.Role)
            .ThenBy(m => m.User.FirstName)
            .ThenBy(m => m.User.LastName)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(m => new CompanyMemberViewModel
            {
                Id = m.Id,
                UserId = m.UserId,
                FullName = m.User.FirstName + " " + m.User.LastName,
                Email = m.User.Email,
                Role = m.Role,
                MonthlySpendingLimit = m.MonthlySpendingLimit,
                SpentThisMonth = db.Bookings
                    .Where(b => b.CompanyId == companyId && b.UserId == m.UserId && b.PaidByCompany
                        && b.CreatedAt >= from && b.CreatedAt < to)
                    .Sum(b => b.ChargedAmount - b.RefundedAmount),
                JoinedAt = m.StartedAt,
                IsMe = m.UserId == userId
            })
            .ToListAsync();

        members.ForEach(m => m.JoinedAt = TurkeyTime.ToLocal(m.JoinedAt));
        return new CompanyMembersViewModel
        {
            Items = members,
            AdminCount = adminCount,
            EmployeeCount = totalCount - adminCount,
            Page = page,
            TotalPages = totalPages
        };
    }

    public async Task<CompanySpendingViewModel> GetSpendingAsync(Guid companyId, DateOnly? month)
    {
        var today = TurkeyTime.Today;
        var thisMonth = TurkeyTime.StartOfMonth(today);
        var monthStart = month is null ? thisMonth : TurkeyTime.StartOfMonth(month.Value);
        if (monthStart > thisMonth)
        {
            monthStart = thisMonth;
        }

        var from = TurkeyTime.ToUtc(monthStart, 0);
        var to = TurkeyTime.ToUtc(monthStart.AddMonths(1), 0);

        // The spending limit counts bookings by the day they were made
        var bookings = await db.Bookings
            .Where(b => b.CompanyId == companyId && b.PaidByCompany && b.CreatedAt >= from && b.CreatedAt < to)
            .OrderByDescending(b => b.StartAt)
            .Select(b => new
            {
                b.Id,
                b.UserId,
                b.User.FirstName,
                b.User.LastName,
                VenueName = b.Venue.Name,
                SpaceName = b.Space.Name,
                SpaceType = b.Space.Type,
                b.StartAt,
                b.EndAt,
                b.RentalMonths,
                b.TotalHours,
                b.CoveredHours,
                b.ChargedAmount,
                b.RefundedAmount,
                b.Status
            })
            .ToListAsync();

        var members = await ActiveMemberships()
            .Where(m => m.CompanyId == companyId)
            .OrderBy(m => m.User.FirstName)
            .ThenBy(m => m.User.LastName)
            .Select(m => new { m.UserId, m.User.FirstName, m.User.LastName, m.User.Email, m.MonthlySpendingLimit })
            .ToListAsync();

        var model = new CompanySpendingViewModel
        {
            Month = monthStart,
            PreviousMonth = monthStart.AddMonths(-1),
            NextMonth = monthStart < thisMonth ? monthStart.AddMonths(1) : null,
            TotalSpent = bookings.Sum(b => b.ChargedAmount - b.RefundedAmount),
            TotalCoveredHours = bookings.Where(b => b.Status != BookingStatus.Cancelled).Sum(b => b.CoveredHours),
            BookingCount = bookings.Count(b => b.Status != BookingStatus.Cancelled)
        };

        foreach (var member in members)
        {
            var own = bookings.Where(b => b.UserId == member.UserId).ToList();
            model.Members.Add(new MemberSpendingViewModel
            {
                UserId = member.UserId,
                FullName = $"{member.FirstName} {member.LastName}",
                Email = member.Email,
                MonthlySpendingLimit = member.MonthlySpendingLimit,
                Spent = own.Sum(b => b.ChargedAmount - b.RefundedAmount),
                CoveredHours = own.Where(b => b.Status != BookingStatus.Cancelled).Sum(b => b.CoveredHours),
                BookingCount = own.Count(b => b.Status != BookingStatus.Cancelled)
            });
        }

        foreach (var b in bookings)
        {
            var start = TurkeyTime.ToLocal(b.StartAt);
            model.Bookings.Add(new CompanyBookingItemViewModel
            {
                Id = b.Id,
                Date = DateOnly.FromDateTime(start),
                StartHour = start.Hour,
                EndHour = start.Hour + b.TotalHours,
                UserId = b.UserId,
                MemberName = $"{b.FirstName} {b.LastName}",
                VenueName = b.VenueName,
                SpaceName = b.SpaceName,
                SpaceType = b.SpaceType,
                TotalHours = b.TotalHours,
                RentalMonths = b.RentalMonths,
                RentalEndDate = b.RentalMonths is null ? null : DateOnly.FromDateTime(TurkeyTime.ToLocal(b.EndAt)).AddDays(-1),
                CoveredHours = b.CoveredHours,
                ChargedAmount = b.ChargedAmount,
                RefundedAmount = b.RefundedAmount,
                Status = b.Status
            });
        }

        return model;
    }

    public async Task<ServiceResult> SetLimitAsync(Guid companyId, Guid membershipId, decimal? limit)
    {
        var member = await FindAsync(companyId, membershipId);
        if (member is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        member.MonthlySpendingLimit = limit;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> MakeAdminAsync(Guid companyId, Guid membershipId)
    {
        var member = await FindAsync(companyId, membershipId);
        if (member is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        member.Role = CompanyRole.Admin;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> MakeEmployeeAsync(Guid companyId, Guid membershipId)
    {
        var member = await FindAsync(companyId, membershipId);
        if (member is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        if (member.Role == CompanyRole.Admin && await IsLastAdminAsync(companyId))
        {
            return ServiceResult.Fail(LastAdmin);
        }

        member.Role = CompanyRole.Employee;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RemoveAsync(Guid userId, Guid companyId, Guid membershipId)
    {
        var member = await FindAsync(companyId, membershipId);
        if (member is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        if (member.UserId == userId)
        {
            return ServiceResult.Fail("You can't remove yourself. Use Leave company on the site.");
        }

        member.EndedAt = DateTime.UtcNow;
        var companyName = await db.Companies.Where(c => c.Id == companyId).Select(c => c.Name).FirstAsync();
        notificationService.Add(member.UserId, "Removed from company", $"You are no longer a member of {companyName}.");

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<CompanyFormViewModel?> GetSettingsAsync(Guid companyId)
    {
        return await db.Companies
            .Where(c => c.Id == companyId)
            .Select(c => new CompanyFormViewModel { Name = c.Name, TaxNumber = c.TaxNumber ?? string.Empty })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult> UpdateSettingsAsync(Guid companyId, CompanyFormViewModel model)
    {
        var company = await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId && c.ClosedAt == null);
        if (company is null)
        {
            return ServiceResult.Fail("Company not found.");
        }

        if (await IsTaxNumberUsedAsync(model.TaxNumber, companyId))
        {
            return ServiceResult.Fail("A company with this tax number is already registered.");
        }

        company.Name = model.Name.Trim();
        company.TaxNumber = model.TaxNumber;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> CloseAsync(Guid companyId)
    {
        var company = await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId && c.ClosedAt == null);
        if (company is null)
        {
            return ServiceResult.Fail("Company not found.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        var now = DateTime.UtcNow;
        company.ClosedAt = now;

        var members = await db.CompanyMemberships.Where(m => m.CompanyId == companyId && m.EndedAt == null).ToListAsync();
        foreach (var member in members)
        {
            member.EndedAt = now;
            notificationService.Add(member.UserId, "Company closed", $"{company.Name} has been closed.");
        }

        await db.Invitations
            .Where(i => i.CompanyId == companyId && i.Status == InvitationStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, InvitationStatus.Cancelled));

        // Subscriptions run until their end date but are not renewed
        await db.Subscriptions
            .Where(s => s.CompanyId == companyId && s.AutoRenew)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.AutoRenew, false));

        // Packages that start later are not paid yet, so they are cancelled
        await db.Subscriptions
            .Where(s => s.CompanyId == companyId && s.Status == SubscriptionStatus.Scheduled)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, SubscriptionStatus.Cancelled));

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult.Success();
    }

    // Admins and venue staff can't be in a company
    private async Task<string?> GetBlockedReasonAsync(Guid userId)
    {
        if (await db.Users.AnyAsync(u => u.Id == userId && u.IsSystemAdmin))
        {
            return "An admin account can't be in a company.";
        }

        if (await db.VenueStaff.AnyAsync(s => s.UserId == userId && s.IsActive))
        {
            return "Venue staff can't be in a company.";
        }

        return null;
    }

    private IQueryable<CompanyMembership> ActiveMemberships()
    {
        return db.CompanyMemberships.ActiveMembership();
    }

    private Task<CompanyMembership?> FindAsync(Guid companyId, Guid membershipId)
    {
        return ActiveMemberships().FirstOrDefaultAsync(m => m.Id == membershipId && m.CompanyId == companyId);
    }

    private async Task<bool> IsLastAdminAsync(Guid companyId)
    {
        return await ActiveMemberships().CountAsync(m => m.CompanyId == companyId && m.Role == CompanyRole.Admin) <= 1;
    }

    private Task<bool> IsTaxNumberUsedAsync(string taxNumber, Guid? exceptCompanyId)
    {
        return db.Companies.AnyAsync(c => c.TaxNumber == taxNumber && c.ClosedAt == null && c.Id != exceptCompanyId);
    }
}
