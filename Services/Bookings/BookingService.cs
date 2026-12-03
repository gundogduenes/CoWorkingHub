using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Notifications;
using CoWorkingHub.Services.Payments;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.ViewModels.Bookings;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Bookings;

public class BookingService(
    AppDbContext db,
    IPaymentProvider paymentProvider,
    IPaymentMethodService paymentMethodService,
    IDeskAllocationService deskService,
    ICorporateBookingService corporateService,
    INotificationService notificationService,
    IBookingEmailService bookingEmailService) : IBookingService
{
    public const int MaxDaysAhead = 60;

    // A private office is rented for 1 to 12 months
    public const int MaxRentalMonths = 12;

    private const int PageSize = 20;

    private const string NotFound = "Booking not found.";

    public async Task<BookingFormViewModel?> GetFormAsync(Guid userId, Guid spaceId, DateOnly? date)
    {
        var space = await FindBookableSpaceAsync(spaceId);
        if (space is null)
        {
            return null;
        }

        var venue = space.Venue;
        var today = TurkeyTime.Today;
        var workingHours = await db.WorkingHours
            .Where(w => w.VenueId == venue.Id)
            .ToListAsync();
        var openDays = workingHours.Where(w => !w.IsClosed).Select(w => w.DayOfWeek).ToList();

        // No date or out of range: first open day from today
        var day = date ?? today;
        if (date is null || day < today || day > today.AddDays(MaxDaysAhead))
        {
            day = today;
            while (openDays.Count > 0 && !openDays.Contains(day.DayOfWeek) && day < today.AddDays(MaxDaysAhead))
            {
                day = day.AddDays(1);
            }
        }

        var model = new BookingFormViewModel
        {
            SpaceId = space.Id,
            SpaceName = space.Name,
            SpaceType = space.Type,
            Capacity = space.Capacity,
            HourlyPrice = space.HourlyPrice,
            MinBookingHours = space.MinBookingHours,
            MaxBookingHours = space.MaxBookingHours,
            VenueId = venue.Id,
            VenueName = venue.Name,
            Address = venue.Address,
            District = venue.District,
            City = venue.City,
            CoverPhotoUrl = space.PhotoUrls.FirstOrDefault() ?? venue.PhotoUrls.FirstOrDefault(),
            FreeCancellationHours = venue.FreeCancellationHours,
            LateCancellationRefundPercent = venue.LateCancellationRefundPercent,
            Date = day,
            MinDate = today,
            MaxDate = today.AddDays(MaxDaysAhead),
            ClosedDays = Enum.GetValues<DayOfWeek>().Where(d => !openDays.Contains(d)).ToList(),
            Hours = space.MinBookingHours,
            BlockedReason = await GetBlockedReasonAsync(userId, space, day)
        };

        if (space.Type == SpaceType.PrivateOffice)
        {
            await SetRentalFormAsync(userId, space, model);
            return model;
        }

        // A desk stands for its pool; other spaces are booked one by one
        var desks = space.Type == SpaceType.Desk ? await GetDeskPoolAsync(space) : new List<Space> { space };
        if (space.Type == SpaceType.Desk)
        {
            model.IsDeskPool = true;
            model.FirstDeskName = desks.First().Name;
            model.LastDeskName = desks.Last().Name;
            model.DeskCount = desks.Count;
        }
        var reservations = await deskService.GetReservingCompaniesAsync(desks.Select(d => d.Id).ToList(), day);

        var company = await corporateService.GetOptionAsync(userId, space, day);
        if (company is not null)
        {
            // In a pool the company's own desk counts if it has one there
            if (space.Type == SpaceType.Desk)
            {
                company.IsReservedDesk = reservations.ContainsValue(company.CompanyId);
            }

            model.Company = new CompanyPaymentViewModel
            {
                CompanyName = company.CompanyName,
                PackageHoursLeft = company.PackageHoursLeft,
                IsReservedDesk = company.IsReservedDesk,
                SpendingLimitLeft = company.SpendingLimitLeft,
                HasCard = company.Card is not null
            };
            model.PayWithCompany = true;
        }

        var hours = GetOpeningHours(workingHours, day);
        model.IsOpen = hours is not null;
        if (hours is not null)
        {
            // A desk reserved for another company is closed for the whole day
            var takenByDesk = new List<HashSet<int>>();
            foreach (var desk in desks)
            {
                var isReserved = reservations.TryGetValue(desk.Id, out var companyId) && companyId != company?.CompanyId;
                if (!isReserved)
                {
                    takenByDesk.Add(await GetTakenHoursAsync(db.Bookings.Where(b => b.SpaceId == desk.Id), day));
                }
            }

            // The user can't book two spaces of the same type at once
            var ownHours = await GetTakenHoursAsync(db.Bookings.Where(b => b.UserId == userId && b.Space.Type == space.Type), day);

            // An hour is open if at least one space is free then
            var now = DateTime.UtcNow;
            for (var hour = hours.Value.Open; hour < hours.Value.Close; hour++)
            {
                model.Slots.Add(new BookingSlotViewModel
                {
                    Hour = hour,
                    IsAvailable = takenByDesk.Any(t => !t.Contains(hour)) && !ownHours.Contains(hour) && TurkeyTime.ToUtc(day, hour) > now
                });
            }
        }

        model.Cards = await GetCardsAsync(userId);
        model.PaymentMethodId = model.Cards.FirstOrDefault(c => c.IsDefault)?.Id ?? model.Cards.FirstOrDefault()?.Id;

        return model;
    }

    public async Task<(ServiceResult Result, Guid? BookingId)> CreateAsync(Guid userId, BookingRequestViewModel model)
    {
        var space = await FindBookableSpaceAsync(model.SpaceId);
        if (space is null)
        {
            return (ServiceResult.Fail("This space can't be booked."), null);
        }

        var venue = space.Venue;
        var blockedReason = await GetBlockedReasonAsync(userId, space, model.Date);
        if (blockedReason is not null)
        {
            return (ServiceResult.Fail(blockedReason), null);
        }

        var today = TurkeyTime.Today;
        if (model.Date < today || model.Date > today.AddDays(MaxDaysAhead))
        {
            return (ServiceResult.Fail($"You can book up to {MaxDaysAhead} days ahead."), null);
        }

        // A private office is rented for whole days from the start day; other spaces for hours of one day
        var isOffice = space.Type == SpaceType.PrivateOffice;
        var startHour = 0;
        var totalHours = 0;
        var rentalEndDate = model.Date;
        DateTime startAt;
        DateTime endAt;
        if (isOffice)
        {
            if (space.MonthlyPrice is null || model.Months < 1 || model.Months > MaxRentalMonths)
            {
                return (ServiceResult.Fail("Please choose how many months."), null);
            }

            rentalEndDate = SubscriptionMonth.GetEndDate(model.Date, model.Months);
            startAt = TurkeyTime.ToUtc(model.Date, 0);
            endAt = TurkeyTime.ToUtc(rentalEndDate.AddDays(1), 0);
        }
        else
        {
            if (model.StartHour is null)
            {
                return (ServiceResult.Fail("Please choose a start time."), null);
            }

            startHour = model.StartHour.Value;
            totalHours = model.Hours;
            if (totalHours < space.MinBookingHours || (space.MaxBookingHours is not null && totalHours > space.MaxBookingHours))
            {
                return (ServiceResult.Fail(HoursRule(space)), null);
            }

            var workingHours = await db.WorkingHours
                .Where(w => w.VenueId == venue.Id)
                .ToListAsync();
            var hours = GetOpeningHours(workingHours, model.Date);
            if (hours is null || startHour < hours.Value.Open || startHour + totalHours > hours.Value.Close)
            {
                return (ServiceResult.Fail("The venue is not open at this time."), null);
            }

            startAt = TurkeyTime.ToUtc(model.Date, startHour);
            endAt = TurkeyTime.ToUtc(model.Date, startHour + totalHours);
            if (startAt <= DateTime.UtcNow)
            {
                return (ServiceResult.Fail("This time has already passed."), null);
            }
        }

        // Company payment, or a saved card, or a new card that is saved first or used only once
        CompanyPaymentOption? company = null;
        Guid? cardId = null;
        string? token = null;
        if (model.PayWithCompany)
        {
            company = isOffice
                ? await corporateService.GetRentOptionAsync(userId)
                : await corporateService.GetOptionAsync(userId, space, model.Date);
            if (company is null)
            {
                return (ServiceResult.Fail("Your company can't pay for this booking."), null);
            }
        }
        else if (model.PaymentMethodId is not null)
        {
            var card = await db.PaymentMethods.FirstOrDefaultAsync(p =>
                p.Id == model.PaymentMethodId && p.UserId == userId && !p.IsDeleted);
            if (card is null || CardExpiry.IsExpired(card.ExpMonth, card.ExpYear))
            {
                return (ServiceResult.Fail("Please choose a valid card."), null);
            }

            cardId = card.Id;
            token = card.ProviderToken;
        }
        else if (model.NewCard is not null && model.SaveCard)
        {
            var (saveResult, newCardId) = await paymentMethodService.AddAsync(userId, model.NewCard);
            if (!saveResult.Succeeded)
            {
                return (saveResult, null);
            }

            cardId = newCardId;
            token = await db.PaymentMethods.Where(p => p.Id == newCardId).Select(p => p.ProviderToken).FirstAsync();

            // The saved card is selected if the form is shown again
            model.PaymentMethodId = newCardId;
        }
        else if (model.NewCard is not null)
        {
            var (expMonth, expYear) = CardExpiry.Parse(model.NewCard.Expiry);
            var tokenResult = await paymentProvider.TokenizeAsync(model.NewCard.CardNumber, expMonth, expYear, model.NewCard.Cvc);
            if (!tokenResult.Succeeded)
            {
                return (ServiceResult.Fail(tokenResult.Error!), null);
            }

            cardId = null;
            token = tokenResult.Token!;
        }
        else
        {
            return (ServiceResult.Fail("Please choose a card."), null);
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        // Locks the space (or the venue's desks) so two people can't book the same hour at once
        if (space.Type == SpaceType.Desk)
        {
            await deskService.LockSpacesAsync(venue.Id);
        }
        else
        {
            await db.Database.ExecuteSqlAsync($"SELECT 1 FROM \"Spaces\" WHERE \"Id\" = {space.Id} FOR UPDATE");
        }

        // One booking of each space type at a time (a desk and a meeting room together is fine);
        // the user row is locked so two tabs can't both pass
        // A company member can rent more than one office
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM \"Users\" WHERE \"Id\" = {userId} FOR UPDATE");
        var hasOwnBooking = !isOffice && await db.Bookings.AnyAsync(b => b.UserId == userId && b.Space.Type == space.Type
            && b.Status != BookingStatus.Cancelled && b.StartAt < endAt && b.EndAt > startAt);
        if (hasOwnBooking)
        {
            var typeName = space.Type switch
            {
                SpaceType.MeetingRoom => "meeting room",
                _ => "desk"
            };
            return (ServiceResult.Fail($"You already have a {typeName} booking at this time."), null);
        }

        // An office must also be free of company package reservations for the whole period
        if (isOffice && !await deskService.IsOfficeFreeAsync(space.Id, model.Date, rentalEndDate))
        {
            return (ServiceResult.Fail("This office is not free for these months anymore."), null);
        }

        // The first free space of the pool is used; the company's own desk comes first
        var desks = space.Type == SpaceType.Desk ? await GetDeskPoolAsync(space) : new List<Space> { space };
        var deskIds = desks.Select(d => d.Id).ToList();
        var busyIds = await db.Bookings
            .Where(b => deskIds.Contains(b.SpaceId) && b.Status != BookingStatus.Cancelled && b.StartAt < endAt && b.EndAt > startAt)
            .Select(b => b.SpaceId)
            .ToListAsync();
        var reservations = await deskService.GetReservingCompaniesAsync(deskIds, model.Date);
        var freeDesks = desks
            .Where(d => !busyIds.Contains(d.Id))
            .Where(d => !reservations.TryGetValue(d.Id, out var companyId) || companyId == company?.CompanyId)
            .OrderByDescending(d => reservations.ContainsKey(d.Id))
            .ToList();
        if (freeDesks.Count == 0)
        {
            return (ServiceResult.Fail(space.Type == SpaceType.Desk ? "No free desk for this period." : "This time is no longer available."), null);
        }

        space = freeDesks[0];

        if (company is not null)
        {
            // Package hours and the limit are read again while the company is locked
            await db.Database.ExecuteSqlAsync($"SELECT 1 FROM \"Companies\" WHERE \"Id\" = {company.CompanyId} FOR UPDATE");
            company = isOffice
                ? await corporateService.GetRentOptionAsync(userId)
                : await corporateService.GetOptionAsync(userId, space, model.Date);
            if (company is null)
            {
                return (ServiceResult.Fail("Your company can't pay for this booking."), null);
            }
        }

        // Package hours are used first; a reserved desk is free
        var coveredHours = 0;
        if (company is not null)
        {
            coveredHours = company.IsReservedDesk ? totalHours : Math.Min(totalHours, company.PackageHoursLeft ?? 0);
        }

        var amount = isOffice
            ? space.MonthlyPrice!.Value * model.Months
            : space.HourlyPrice * (totalHours - coveredHours);
        if (company is not null && amount > 0)
        {
            if (company.Card is null)
            {
                return (ServiceResult.Fail("Your company has no valid card to pay for the extra hours."), null);
            }

            if (company.SpendingLimitLeft is not null && amount > company.SpendingLimitLeft)
            {
                return (ServiceResult.Fail($"This booking is over your monthly company limit. Limit left: ₺{company.SpendingLimitLeft:N2}."), null);
            }

            cardId = company.Card.Id;
            token = company.Card.ProviderToken;
        }

        var commissionRate = await db.PlatformSettings.Select(s => s.BookingCommissionRate).FirstAsync();
        var commission = PaymentMath.Commission(amount, commissionRate);

        ProviderResult? charge = null;
        if (amount > 0)
        {
            charge = await paymentProvider.ChargeAsync(token!, amount);
            if (!charge.Succeeded)
            {
                db.Payments.Add(new Payment
                {
                    Type = PaymentType.Booking,
                    Status = PaymentStatus.Failed,
                    Amount = amount,
                    PaymentMethodId = cardId,
                    PayerUserId = userId,
                    CompanyId = company?.CompanyId,
                    VenueId = venue.Id,
                    FailureReason = charge.Error
                });
                await db.SaveChangesAsync();
                await transaction.CommitAsync();

                return (ServiceResult.Fail(charge.Error!), null);
            }
        }

        var booking = new Booking
        {
            SpaceId = space.Id,
            VenueId = venue.Id,
            UserId = userId,
            StartAt = startAt,
            EndAt = endAt,
            HourlyPrice = space.HourlyPrice,
            TotalHours = totalHours,
            RentalMonths = isOffice ? model.Months : null,
            MonthlyPrice = isOffice ? space.MonthlyPrice : null,
            CoveredHours = coveredHours,
            ChargedAmount = amount,
            PaymentMethodId = amount > 0 ? cardId : null,
            CompanyId = company?.CompanyId,
            SubscriptionId = company?.Subscription?.Id,
            PaidByCompany = company is not null,
            CommissionRate = commissionRate,
            CommissionAmount = commission
        };
        db.Bookings.Add(booking);

        if (charge is not null)
        {
            db.Payments.Add(new Payment
            {
                Type = PaymentType.Booking,
                Status = PaymentStatus.Succeeded,
                Amount = amount,
                CommissionAmount = commission,
                PaymentMethodId = cardId,
                PayerUserId = userId,
                CompanyId = company?.CompanyId,
                VenueId = venue.Id,
                BookingId = booking.Id,
                ProviderReference = charge.Reference
            });
        }

        var paidBy = company is null ? "" : $" Paid by {company.CompanyName}.";
        var when = isOffice
            ? $"from {model.Date:dd.MM.yyyy} to {rentalEndDate:dd.MM.yyyy}"
            : $"on {model.Date:dd.MM.yyyy}, {startHour:00}:00-{startHour + totalHours:00}:00";
        notificationService.Add(userId, "Booking confirmed", $"{space.Name} at {venue.Name} {when}.{paidBy}");

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            // The money goes back if the booking can't be saved
            if (charge is not null)
            {
                await paymentProvider.RefundAsync(charge.Reference!, amount);
            }

            throw;
        }

        await bookingEmailService.SendConfirmedAsync(booking.Id);
        return (ServiceResult.Success(), booking.Id);
    }

    public async Task<MyBookingsViewModel> GetMineAsync(Guid userId, string? tab, int page)
    {
        var now = DateTime.UtcNow;
        var mine = db.Bookings.Where(b => b.UserId == userId);

        var upcoming = mine.Where(b => b.Status == BookingStatus.Confirmed && b.EndAt > now);
        var past = mine.Where(b => b.Status == BookingStatus.Completed || (b.Status == BookingStatus.Confirmed && b.EndAt <= now));
        var cancelled = mine.Where(b => b.Status == BookingStatus.Cancelled);

        tab = tab is "past" or "cancelled" ? tab : "upcoming";
        var query = tab switch
        {
            "past" => past.OrderByDescending(b => b.StartAt),
            "cancelled" => cancelled.OrderByDescending(b => b.CancelledAt),
            _ => upcoming.OrderBy(b => b.StartAt)
        };

        var upcomingCount = await upcoming.CountAsync();
        var pastCount = await past.CountAsync();
        var cancelledCount = await cancelled.CountAsync();
        var totalCount = tab switch
        {
            "past" => pastCount,
            "cancelled" => cancelledCount,
            _ => upcomingCount
        };
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        return new MyBookingsViewModel
        {
            Tab = tab,
            UpcomingCount = upcomingCount,
            PastCount = pastCount,
            CancelledCount = cancelledCount,
            Items = await ToListItemsAsync(query.Skip((page - 1) * PageSize).Take(PageSize)),
            Page = page,
            TotalPages = totalPages,

            // The booking happening now, or else the next one; shown on every tab
            NextBooking = (await ToListItemsAsync(upcoming.OrderBy(b => b.StartAt).Take(1))).FirstOrDefault()
        };
    }

    public async Task<BookingDetailsViewModel?> GetDetailsAsync(Guid userId, Guid bookingId)
    {
        var booking = await db.Bookings
            .AsNoTracking()
            .Include(b => b.Venue)
            .Include(b => b.Space)
            .Include(b => b.PaymentMethod)
            .Include(b => b.Company)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId);
        if (booking is null)
        {
            return null;
        }

        var venue = booking.Venue;
        var showWifi = booking.Status == BookingStatus.Confirmed;
        var freeUntil = TurkeyTime.FreeCancellationDeadline(booking.StartAt, venue.FreeCancellationHours);

        var checkIn = await db.CheckIns
            .Where(c => c.BookingId == booking.Id)
            .OrderByDescending(c => c.CheckedInAt)
            .FirstOrDefaultAsync();

        return new BookingDetailsViewModel
        {
            Id = booking.Id,
            VenueId = venue.Id,
            VenueName = venue.Name,
            SpaceName = booking.Space.Name,
            SpaceType = booking.Space.Type,
            Address = venue.Address,
            WifiName = showWifi ? venue.WifiName : null,
            WifiPassword = showWifi ? venue.WifiPassword : null,
            City = venue.City,
            District = venue.District,
            CoverPhotoUrl = venue.PhotoUrls.FirstOrDefault(),
            StartAt = TurkeyTime.ToLocal(booking.StartAt),
            EndAt = TurkeyTime.ToLocal(booking.EndAt),
            TotalHours = booking.TotalHours,
            RentalMonths = booking.RentalMonths,
            MonthlyPrice = booking.MonthlyPrice,
            HourlyPrice = booking.HourlyPrice,
            ChargedAmount = booking.ChargedAmount,
            RefundedAmount = booking.RefundedAmount,
            Status = booking.Status,
            CardBrand = booking.PaymentMethod?.Brand,
            CardLast4 = booking.PaymentMethod?.Last4,
            PaidByCompany = booking.PaidByCompany,
            CompanyName = booking.Company?.Name,
            CoveredHours = booking.CoveredHours,
            CheckedInAt = checkIn is null ? null : TurkeyTime.ToLocal(checkIn.CheckedInAt),
            CheckedOutAt = checkIn?.CheckedOutAt is null ? null : TurkeyTime.ToLocal(checkIn.CheckedOutAt.Value),
            CreatedAt = TurkeyTime.ToLocal(booking.CreatedAt),
            CancelledAt = booking.CancelledAt is null ? null : TurkeyTime.ToLocal(booking.CancelledAt.Value),
            CancelReason = booking.CancelReason,
            FreeCancellationHours = venue.FreeCancellationHours,
            LateCancellationRefundPercent = venue.LateCancellationRefundPercent,
            CanCancel = CanCancel(booking),
            IsFreeCancellation = TurkeyTime.IsWithinCancellationWindow(booking.StartAt, venue.FreeCancellationHours),
            FreeCancellationUntil = TurkeyTime.ToLocal(freeUntil),
            CancelRefundAmount = GetRefundAmount(booking, venue)
        };
    }

    public async Task<ServiceResult> CancelAsync(Guid userId, Guid bookingId)
    {
        var booking = await db.Bookings
            .Include(b => b.Venue)
            .Include(b => b.Space)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId);
        if (booking is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        if (!CanCancel(booking))
        {
            return ServiceResult.Fail("Only upcoming bookings can be cancelled.");
        }

        var refund = GetRefundAmount(booking, booking.Venue);
        var result = await CancelWithRefundAsync(booking, refund, "Cancelled by the customer.");
        if (result.Succeeded)
        {
            notificationService.Add(userId, "Booking cancelled",
                $"{booking.Space.Name} at {booking.Venue.Name}. Refund: ₺{refund:N2}.");
            await db.SaveChangesAsync();
            await bookingEmailService.SendCancelledAsync(booking.Id, null);
        }

        return result;
    }

    public async Task<ServiceResult> CancelByVenueAsync(Guid venueId, Guid bookingId, string reason)
    {
        var booking = await db.Bookings
            .Include(b => b.Venue)
            .Include(b => b.Space)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.VenueId == venueId);
        if (booking is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        if (!CanCancel(booking))
        {
            return ServiceResult.Fail("Only upcoming bookings can be cancelled.");
        }

        reason = reason.Trim();
        var result = await CancelWithRefundAsync(booking, booking.ChargedAmount, $"Cancelled by the venue: {reason}");
        if (result.Succeeded)
        {
            var start = TurkeyTime.ToLocal(booking.StartAt);
            notificationService.Add(booking.UserId, "Booking cancelled by the venue",
                $"{booking.Space.Name} at {booking.Venue.Name} on {start:dd.MM.yyyy HH:mm}. Reason: {reason} Full refund: ₺{booking.ChargedAmount:N2}.");
            await db.SaveChangesAsync();
            await bookingEmailService.SendCancelledAsync(booking.Id, $"Cancelled by the venue: {reason}");
        }

        return result;
    }

    public async Task CancelUpcomingForDeletedUserAsync(Guid userId)
    {
        var now = DateTime.UtcNow;
        var bookings = await db.Bookings
            .Where(b => b.UserId == userId && b.Status == BookingStatus.Confirmed && b.StartAt > now)
            .ToListAsync();

        foreach (var booking in bookings)
        {
            await CancelWithRefundAsync(booking, booking.ChargedAmount, "The account was deleted.");
        }
    }

    public async Task CancelUpcomingForSubscriptionAsync(Guid subscriptionId)
    {
        var now = DateTime.UtcNow;
        var bookings = await db.Bookings
            .Include(b => b.Venue)
            .Include(b => b.Space)
            .Where(b => b.SubscriptionId == subscriptionId && b.Status == BookingStatus.Confirmed && b.StartAt > now)
            .ToListAsync();

        var cancelledIds = new List<Guid>();
        foreach (var booking in bookings)
        {
            var result = await CancelWithRefundAsync(booking, booking.ChargedAmount, "The company subscription ended.");
            if (result.Succeeded)
            {
                var start = TurkeyTime.ToLocal(booking.StartAt);
                notificationService.Add(booking.UserId, "Booking cancelled",
                    $"{booking.Space.Name} at {booking.Venue.Name} on {start:dd.MM.yyyy HH:mm}. Your company's subscription ended.");
                cancelledIds.Add(booking.Id);
            }
        }

        await db.SaveChangesAsync();
        foreach (var id in cancelledIds)
        {
            await bookingEmailService.SendCancelledAsync(id, "Your company's subscription ended.");
        }
    }

    // Refunds through the provider, saves a refund payment and cancels the booking
    private async Task<ServiceResult> CancelWithRefundAsync(Booking booking, decimal refund, string reason)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        // The booking is locked and read again, so it can't be refunded twice
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM \"Bookings\" WHERE \"Id\" = {booking.Id} FOR UPDATE");
        await db.Entry(booking).ReloadAsync();
        if (!CanCancel(booking))
        {
            return ServiceResult.Fail("Only upcoming bookings can be cancelled.");
        }

        Payment? refundPayment = null;
        if (refund > 0)
        {
            var payment = await db.Payments.FirstOrDefaultAsync(p => p.BookingId == booking.Id
                && p.Type == PaymentType.Booking && p.Status == PaymentStatus.Succeeded);
            if (payment?.ProviderReference is null)
            {
                return ServiceResult.Fail("The payment of this booking was not found.");
            }

            var result = await paymentProvider.RefundAsync(payment.ProviderReference, refund);
            if (!result.Succeeded)
            {
                return ServiceResult.Fail(result.Error!);
            }

            // Commission goes down by the same share
            refundPayment = new Payment
            {
                Type = PaymentType.Refund,
                Status = PaymentStatus.Succeeded,
                Amount = refund,
                CommissionAmount = PaymentMath.Share(payment.CommissionAmount, refund, payment.Amount),
                PaymentMethodId = payment.PaymentMethodId,
                PayerUserId = payment.PayerUserId,
                CompanyId = payment.CompanyId,
                VenueId = payment.VenueId,
                BookingId = booking.Id,
                OriginalPaymentId = payment.Id,
                ProviderReference = result.Reference
            };
            db.Payments.Add(refundPayment);
        }

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = DateTime.UtcNow;
        booking.CancelReason = reason;
        booking.RefundedAmount = refund;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult.Success();
    }

    // Private office form: the month counts the office is free for from the start day, and the company card
    private async Task SetRentalFormAsync(Guid userId, Space space, BookingFormViewModel model)
    {
        // An office can start on any day, even when the venue is closed
        model.ClosedDays = new List<DayOfWeek>();
        model.MonthlyPrice = space.MonthlyPrice ?? 0;
        for (var months = 1; months <= MaxRentalMonths; months++)
        {
            var endDate = SubscriptionMonth.GetEndDate(model.Date, months);
            if (!await deskService.IsOfficeFreeAsync(space.Id, model.Date, endDate))
            {
                break;
            }

            model.MonthOptions.Add(new RentMonthOptionViewModel
            {
                Months = months,
                EndDate = endDate,
                Price = model.MonthlyPrice * months
            });
        }

        var company = await corporateService.GetRentOptionAsync(userId);
        if (company is not null)
        {
            model.Company = new CompanyPaymentViewModel
            {
                CompanyName = company.CompanyName,
                SpendingLimitLeft = company.SpendingLimitLeft,
                HasCard = company.Card is not null
            };
            model.PayWithCompany = true;
        }

        model.Cards = await GetCardsAsync(userId);
        model.PaymentMethodId = model.Cards.FirstOrDefault(c => c.IsDefault)?.Id ?? model.Cards.FirstOrDefault()?.Id;
    }

    private async Task<Space?> FindBookableSpaceAsync(Guid spaceId)
    {
        return await db.Spaces
            .Include(s => s.Venue)
            .FirstOrDefaultAsync(s => s.Id == spaceId && !s.IsDeleted && s.Status == SpaceStatus.Active
                && (s.Type != SpaceType.PrivateOffice || s.MonthlyPrice != null)
                && s.Venue.Status == VenueStatus.Active && s.Venue.PublishedAt != null);
    }

    // Active desks in the same zone with the same settings, in the manager's order
    private async Task<List<Space>> GetDeskPoolAsync(Space desk)
    {
        return await db.Spaces
            .Where(s => s.VenueId == desk.VenueId && s.ZoneId == desk.ZoneId && s.Type == SpaceType.Desk
                && !s.IsDeleted && s.Status == SpaceStatus.Active
                && s.HourlyPrice == desk.HourlyPrice && s.Capacity == desk.Capacity && s.Access == desk.Access
                && s.MinBookingHours == desk.MinBookingHours && s.MaxBookingHours == desk.MaxBookingHours)
            .OrderBy(s => s.PositionIndex)
            .ThenBy(s => s.CreatedAt)
            .ToListAsync();
    }

    private static async Task<List<BookingListItemViewModel>> ToListItemsAsync(IQueryable<Booking> query)
    {
        var items = await query
            .Select(b => new
            {
                b.Id,
                VenueName = b.Venue.Name,
                SpaceName = b.Space.Name,
                SpaceType = b.Space.Type,
                b.Venue.City,
                b.Venue.District,
                VenuePhotos = b.Venue.PhotoUrls,
                b.StartAt,
                b.EndAt,
                b.TotalHours,
                b.RentalMonths,
                b.MonthlyPrice,
                b.ChargedAmount,
                b.RefundedAmount,
                b.Status,
                b.PaidByCompany,
                CompanyName = b.Company != null ? b.Company.Name : null
            })
            .ToListAsync();

        return items.Select(b => new BookingListItemViewModel
        {
            Id = b.Id,
            VenueName = b.VenueName,
            SpaceName = b.SpaceName,
            SpaceType = b.SpaceType,
            City = b.City,
            District = b.District,
            CoverPhotoUrl = b.VenuePhotos.FirstOrDefault(),
            StartAt = TurkeyTime.ToLocal(b.StartAt),
            EndAt = TurkeyTime.ToLocal(b.EndAt),
            TotalHours = b.TotalHours,
            RentalMonths = b.RentalMonths,
            MonthlyPrice = b.MonthlyPrice,
            ChargedAmount = b.ChargedAmount,
            RefundedAmount = b.RefundedAmount,
            Status = b.Status,
            PaidByCompany = b.PaidByCompany,
            CompanyName = b.CompanyName
        }).ToList();
    }

    private async Task<string?> GetBlockedReasonAsync(Guid userId, Space space, DateOnly day)
    {
        var venueId = space.VenueId;
        if (await db.Users.AnyAsync(u => u.Id == userId && u.IsSystemAdmin))
        {
            return "An admin account can't make bookings.";
        }

        if (await db.VenueStaff.AnyAsync(s => s.UserId == userId && s.VenueId == venueId && s.IsActive))
        {
            return "You can't book at your own venue.";
        }

        if (space.Type == SpaceType.PrivateOffice && await corporateService.GetRentOptionAsync(userId) is null)
        {
            return "Only company members can rent private offices.";
        }

        if (space.Access == CustomerAccess.CorporateOnly
            && !await corporateService.CanBookCorporateOnlyAsync(userId, venueId, day))
        {
            return "Only members of companies subscribed at this venue can book this space.";
        }

        return null;
    }

    private async Task<List<CardOptionViewModel>> GetCardsAsync(Guid userId)
    {
        var cards = await db.PaymentMethods
            .Where(p => p.UserId == userId && !p.IsDeleted)
            .OrderByDescending(p => p.IsDefault)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();

        return cards
            .Where(p => !CardExpiry.IsExpired(p.ExpMonth, p.ExpYear))
            .Select(p => new CardOptionViewModel
            {
                Id = p.Id,
                Brand = p.Brand,
                Last4 = p.Last4,
                ExpMonth = p.ExpMonth,
                ExpYear = p.ExpYear,
                IsDefault = p.IsDefault
            })
            .ToList();
    }

    // Booked hours of a local day; the query picks a space's or a user's bookings
    private static async Task<HashSet<int>> GetTakenHoursAsync(IQueryable<Booking> query, DateOnly day)
    {
        var (dayStart, dayEnd) = TurkeyTime.DayRange(day);

        var bookings = await query
            .Where(b => b.Status != BookingStatus.Cancelled
                && b.StartAt < dayEnd && b.EndAt > dayStart)
            .Select(b => new { b.StartAt, b.EndAt })
            .ToListAsync();

        var taken = new HashSet<int>();
        foreach (var booking in bookings)
        {
            for (var hour = 0; hour < 24; hour++)
            {
                var start = TurkeyTime.ToUtc(day, hour);
                if (booking.StartAt < start.AddHours(1) && booking.EndAt > start)
                {
                    taken.Add(hour);
                }
            }
        }

        return taken;
    }

    // Opening and closing hour of a day (24 = midnight), or null if closed
    private static (int Open, int Close)? GetOpeningHours(List<WorkingHour> workingHours, DateOnly day)
    {
        var hour = workingHours.FirstOrDefault(w => w.DayOfWeek == day.DayOfWeek);
        if (hour is null || hour.IsClosed)
        {
            return null;
        }

        return (hour.OpenTime.Hour, WorkingHourTime.ToHour(hour.CloseTime));
    }

    private static bool CanCancel(Booking booking)
    {
        return booking.Status == BookingStatus.Confirmed && booking.StartAt > DateTime.UtcNow;
    }

    // Full refund before the free-cancellation deadline, then the venue's percent
    private static decimal GetRefundAmount(Booking booking, Venue venue)
    {
        if (!CanCancel(booking))
        {
            return 0;
        }

        if (TurkeyTime.IsWithinCancellationWindow(booking.StartAt, venue.FreeCancellationHours))
        {
            return booking.ChargedAmount;
        }

        return PaymentMath.Percent(booking.ChargedAmount, venue.LateCancellationRefundPercent);
    }

    private static string HoursRule(Space space)
    {
        return space.MaxBookingHours is null
            ? $"This space can be booked for at least {space.MinBookingHours} hours."
            : $"This space can be booked for {space.MinBookingHours} to {space.MaxBookingHours} hours.";
    }
}
