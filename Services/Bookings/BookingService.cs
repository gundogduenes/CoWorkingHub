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
    INotificationService notificationService) : IBookingService
{
    public const int MaxDaysAhead = 60;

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
            BlockedReason = await GetBlockedReasonAsync(userId, venue.Id)
        };

        var hours = GetOpeningHours(workingHours, day);
        model.IsOpen = hours is not null;
        if (hours is not null)
        {
            var taken = await GetTakenHoursAsync(space.Id, day);

            // A desk reserved for a company is closed for the whole day
            var isReserved = space.Type == SpaceType.Desk && await deskService.IsReservedAsync(space.Id, day);
            var now = DateTime.UtcNow;
            for (var hour = hours.Value.Open; hour < hours.Value.Close; hour++)
            {
                model.Slots.Add(new BookingSlotViewModel
                {
                    Hour = hour,
                    IsAvailable = !isReserved && !taken.Contains(hour) && TurkeyTime.ToUtc(day, hour) > now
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
        var blockedReason = await GetBlockedReasonAsync(userId, venue.Id);
        if (blockedReason is not null)
        {
            return (ServiceResult.Fail(blockedReason), null);
        }

        var today = TurkeyTime.Today;
        if (model.Date < today || model.Date > today.AddDays(MaxDaysAhead))
        {
            return (ServiceResult.Fail($"You can book up to {MaxDaysAhead} days ahead."), null);
        }

        var startHour = model.StartHour!.Value;
        var totalHours = model.Hours;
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

        var startAt = TurkeyTime.ToUtc(model.Date, startHour);
        var endAt = TurkeyTime.ToUtc(model.Date, startHour + totalHours);
        if (startAt <= DateTime.UtcNow)
        {
            return (ServiceResult.Fail("This time has already passed."), null);
        }

        // A saved card, or a new card that is saved first or used only once
        Guid? cardId;
        string token;
        if (model.PaymentMethodId is not null)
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

        var commissionRate = await db.PlatformSettings.Select(s => s.BookingCommissionRate).FirstAsync();
        var amount = space.HourlyPrice * totalHours;
        var commission = Math.Round(amount * commissionRate / 100, 2);

        await using var transaction = await db.Database.BeginTransactionAsync();

        // Locks the space so two people can't book the same hour at once
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM \"Spaces\" WHERE \"Id\" = {space.Id} FOR UPDATE");

        var isTaken = await db.Bookings.AnyAsync(b => b.SpaceId == space.Id && b.Status != BookingStatus.Cancelled
            && b.StartAt < endAt && b.EndAt > startAt);
        if (isTaken)
        {
            return (ServiceResult.Fail("This time is no longer available."), null);
        }

        if (space.Type == SpaceType.Desk && await deskService.IsReservedAsync(space.Id, model.Date))
        {
            return (ServiceResult.Fail("This desk is reserved for a company on this day."), null);
        }

        var charge = await paymentProvider.ChargeAsync(token, amount);
        if (!charge.Succeeded)
        {
            db.Payments.Add(new Payment
            {
                Type = PaymentType.Booking,
                Status = PaymentStatus.Failed,
                Amount = amount,
                PaymentMethodId = cardId,
                PayerUserId = userId,
                VenueId = venue.Id,
                FailureReason = charge.Error
            });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return (ServiceResult.Fail(charge.Error!), null);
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
            ChargedAmount = amount,
            PaymentMethodId = cardId,
            CommissionRate = commissionRate,
            CommissionAmount = commission
        };
        db.Bookings.Add(booking);

        db.Payments.Add(new Payment
        {
            Type = PaymentType.Booking,
            Status = PaymentStatus.Succeeded,
            Amount = amount,
            CommissionAmount = commission,
            PaymentMethodId = cardId,
            PayerUserId = userId,
            VenueId = venue.Id,
            BookingId = booking.Id,
            ProviderReference = charge.Reference
        });

        notificationService.Add(userId, "Booking confirmed",
            $"{space.Name} at {venue.Name} on {model.Date:dd.MM.yyyy}, {startHour:00}:00-{startHour + totalHours:00}:00.");

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            // The money goes back if the booking can't be saved
            await paymentProvider.RefundAsync(charge.Reference!, amount);
            throw;
        }

        return (ServiceResult.Success(), booking.Id);
    }

    public async Task<MyBookingsViewModel> GetMineAsync(Guid userId, string? tab)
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
                b.ChargedAmount,
                b.RefundedAmount,
                b.Status
            })
            .ToListAsync();

        return new MyBookingsViewModel
        {
            Tab = tab,
            UpcomingCount = await upcoming.CountAsync(),
            PastCount = await past.CountAsync(),
            CancelledCount = await cancelled.CountAsync(),
            Items = items.Select(b => new BookingListItemViewModel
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
                ChargedAmount = b.ChargedAmount,
                RefundedAmount = b.RefundedAmount,
                Status = b.Status
            }).ToList()
        };
    }

    public async Task<BookingDetailsViewModel?> GetDetailsAsync(Guid userId, Guid bookingId)
    {
        var booking = await db.Bookings
            .AsNoTracking()
            .Include(b => b.Venue)
            .Include(b => b.Space)
            .Include(b => b.PaymentMethod)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId);
        if (booking is null)
        {
            return null;
        }

        var venue = booking.Venue;
        var freeUntil = booking.StartAt.AddHours(-venue.FreeCancellationHours);

        return new BookingDetailsViewModel
        {
            Id = booking.Id,
            VenueId = venue.Id,
            VenueName = venue.Name,
            SpaceName = booking.Space.Name,
            SpaceType = booking.Space.Type,
            Address = venue.Address,
            City = venue.City,
            District = venue.District,
            CoverPhotoUrl = venue.PhotoUrls.FirstOrDefault(),
            StartAt = TurkeyTime.ToLocal(booking.StartAt),
            EndAt = TurkeyTime.ToLocal(booking.EndAt),
            TotalHours = booking.TotalHours,
            HourlyPrice = booking.HourlyPrice,
            ChargedAmount = booking.ChargedAmount,
            RefundedAmount = booking.RefundedAmount,
            Status = booking.Status,
            CardBrand = booking.PaymentMethod?.Brand,
            CardLast4 = booking.PaymentMethod?.Last4,
            CreatedAt = TurkeyTime.ToLocal(booking.CreatedAt),
            CancelledAt = booking.CancelledAt is null ? null : TurkeyTime.ToLocal(booking.CancelledAt.Value),
            CancelReason = booking.CancelReason,
            FreeCancellationHours = venue.FreeCancellationHours,
            LateCancellationRefundPercent = venue.LateCancellationRefundPercent,
            CanCancel = CanCancel(booking),
            IsFreeCancellation = DateTime.UtcNow <= freeUntil,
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

    // Refunds through the provider, saves a refund payment and cancels the booking
    private async Task<ServiceResult> CancelWithRefundAsync(Booking booking, decimal refund, string reason)
    {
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
                CommissionAmount = Math.Round(payment.CommissionAmount * refund / payment.Amount, 2),
                PaymentMethodId = payment.PaymentMethodId,
                PayerUserId = payment.PayerUserId,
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

        return ServiceResult.Success();
    }

    private async Task<Space?> FindBookableSpaceAsync(Guid spaceId)
    {
        return await db.Spaces
            .Include(s => s.Venue)
            .FirstOrDefaultAsync(s => s.Id == spaceId && !s.IsDeleted && s.Status == SpaceStatus.Active
                && s.Access == CustomerAccess.Everyone
                && s.Venue.Status == VenueStatus.Active && s.Venue.PublishedAt != null);
    }

    private async Task<string?> GetBlockedReasonAsync(Guid userId, Guid venueId)
    {
        if (await db.Users.AnyAsync(u => u.Id == userId && u.IsSystemAdmin))
        {
            return "An admin account can't make bookings.";
        }

        if (await db.VenueStaff.AnyAsync(s => s.UserId == userId && s.VenueId == venueId && s.IsActive))
        {
            return "You can't book at your own venue.";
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

    // Booked hours of a space on a local day
    private async Task<HashSet<int>> GetTakenHoursAsync(Guid spaceId, DateOnly day)
    {
        var dayStart = TurkeyTime.ToUtc(day, 0);
        var dayEnd = TurkeyTime.ToUtc(day, 24);

        var bookings = await db.Bookings
            .Where(b => b.SpaceId == spaceId && b.Status != BookingStatus.Cancelled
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

        var close = hour.CloseTime == new TimeOnly(23, 59, 59) ? 24 : hour.CloseTime.Hour;
        return (hour.OpenTime.Hour, close);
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

        if (DateTime.UtcNow <= booking.StartAt.AddHours(-venue.FreeCancellationHours))
        {
            return booking.ChargedAmount;
        }

        return Math.Round(booking.ChargedAmount * venue.LateCancellationRefundPercent / 100m, 2);
    }

    private static string HoursRule(Space space)
    {
        return space.MaxBookingHours is null
            ? $"This space can be booked for at least {space.MinBookingHours} hours."
            : $"This space can be booked for {space.MinBookingHours} to {space.MaxBookingHours} hours.";
    }
}
