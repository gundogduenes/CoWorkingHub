using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.Admin;
using CoWorkingHub.ViewModels.Bookings;
using CoWorkingHub.ViewModels.Home;
using CoWorkingHub.ViewModels.Reviews;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Reviews;

public class ReviewService(AppDbContext db) : IReviewService
{
    public const int ReviewDays = 7;
    public const int CommentMaxLength = 1000;
    private const int PageSize = 20;

    public async Task<ServiceResult> AddVenueReviewAsync(Guid userId, Guid bookingId, int rating, string? comment)
    {
        if (rating < 1 || rating > 5)
        {
            return ServiceResult.Fail("Please choose 1 to 5 stars.");
        }

        comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (comment is not null && comment.Length > CommentMaxLength)
        {
            return ServiceResult.Fail("The comment can be at most 1000 characters.");
        }

        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId);
        if (booking is null)
        {
            return ServiceResult.Fail("Booking not found.");
        }

        var now = DateTime.UtcNow;
        if (booking.Status == BookingStatus.Cancelled || booking.EndAt > now)
        {
            return ServiceResult.Fail("You can rate a booking after it ends.");
        }

        if (booking.EndAt.AddDays(ReviewDays) < now)
        {
            return ServiceResult.Fail("Bookings can only be rated within 7 days.");
        }

        if (await db.VenueReviews.AnyAsync(r => r.BookingId == bookingId))
        {
            return ServiceResult.Fail("You already rated this booking.");
        }

        db.VenueReviews.Add(new VenueReview
        {
            BookingId = booking.Id,
            VenueId = booking.VenueId,
            UserId = userId,
            Rating = rating,
            Comment = comment
        });
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ReviewableBookingViewModel?> GetReviewableBookingAsync(Guid userId, Guid venueId)
    {
        var now = DateTime.UtcNow;
        var from = now.AddDays(-ReviewDays);

        var booking = await db.Bookings
            .Where(b => b.UserId == userId && b.VenueId == venueId
                && b.Status != BookingStatus.Cancelled
                && b.EndAt <= now && b.EndAt >= from
                && !db.VenueReviews.Any(r => r.BookingId == b.Id))
            .OrderByDescending(b => b.EndAt)
            .Select(b => new { b.Id, SpaceName = b.Space.Name, b.StartAt, b.EndAt })
            .FirstOrDefaultAsync();
        if (booking is null)
        {
            return null;
        }

        return new ReviewableBookingViewModel
        {
            BookingId = booking.Id,
            SpaceName = booking.SpaceName,
            StartAt = TurkeyTime.ToLocal(booking.StartAt),
            EndAt = TurkeyTime.ToLocal(booking.EndAt)
        };
    }

    public async Task SetBookingReviewsAsync(List<BookingListItemViewModel> bookings)
    {
        var ids = bookings.Select(b => b.Id).ToList();
        var reviews = await db.VenueReviews
            .Where(r => ids.Contains(r.BookingId))
            .Select(r => new { r.BookingId, r.Rating, r.Comment })
            .ToDictionaryAsync(r => r.BookingId);

        // Booking times are in Turkey time
        var now = TurkeyTime.Now;
        foreach (var booking in bookings)
        {
            if (reviews.TryGetValue(booking.Id, out var review))
            {
                booking.ReviewRating = review.Rating;
                booking.ReviewComment = review.Comment;
            }
            else
            {
                booking.CanReview = booking.Status != BookingStatus.Cancelled
                    && booking.EndAt <= now
                    && now <= booking.EndAt.AddDays(ReviewDays);
            }
        }
    }

    public async Task<ReviewSummaryViewModel> GetVenueSummaryAsync(Guid venueId)
    {
        var reviews = db.VenueReviews.Where(r => r.VenueId == venueId);

        return new ReviewSummaryViewModel
        {
            ReviewCount = await reviews.CountAsync(),
            AverageRating = await reviews.Select(r => (double?)r.Rating).AverageAsync() ?? 0
        };
    }

    public async Task<int[]> GetStarCountsAsync(Guid venueId)
    {
        var counts = await db.VenueReviews
            .Where(r => r.VenueId == venueId)
            .GroupBy(r => r.Rating)
            .Select(g => new { Rating = g.Key, Count = g.Count() })
            .ToListAsync();

        var starCounts = new int[5];
        foreach (var row in counts)
        {
            starCounts[row.Rating - 1] = row.Count;
        }

        return starCounts;
    }

    public async Task<Dictionary<Guid, ReviewSummaryViewModel>> GetVenueSummariesAsync(List<Guid> venueIds)
    {
        var rows = await db.VenueReviews
            .Where(r => venueIds.Contains(r.VenueId))
            .GroupBy(r => r.VenueId)
            .Select(g => new { VenueId = g.Key, Count = g.Count(), Average = g.Average(r => (double)r.Rating) })
            .ToListAsync();

        return rows.ToDictionary(r => r.VenueId, r => new ReviewSummaryViewModel
        {
            ReviewCount = r.Count,
            AverageRating = r.Average
        });
    }

    public async Task<List<VenueReviewItemViewModel>> GetVenueReviewsAsync(Guid venueId, int? rating)
    {
        var query = db.VenueReviews
            .Where(r => r.VenueId == venueId && (rating == null || r.Rating == rating))
            .OrderByDescending(r => r.CreatedAt);

        return await ToItemsAsync(query);
    }

    public async Task<ReviewSummaryViewModel> GetAllVenuesSummaryAsync()
    {
        return new ReviewSummaryViewModel
        {
            ReviewCount = await db.VenueReviews.CountAsync(),
            AverageRating = await db.VenueReviews.Select(r => (double?)r.Rating).AverageAsync() ?? 0
        };
    }

    public async Task<List<HomeReviewViewModel>> GetFeaturedAsync(int count)
    {
        // Highest ratings first (4 and 5 stars with a comment), newest first within the same rating
        var query = db.VenueReviews
            .Where(r => r.Rating >= 4 && r.Comment != null && r.Comment != "")
            .OrderByDescending(r => r.Rating)
            .ThenByDescending(r => r.CreatedAt)
            .Take(count);

        var items = await ToItemsAsync(query);

        return items
            .OrderByDescending(r => r.Rating)
            .ThenByDescending(r => r.CreatedAt)
            .Select(r => new HomeReviewViewModel
            {
                Rating = r.Rating,
                CustomerName = r.CustomerName,
                CreatedAt = r.CreatedAt,
                Comment = r.Comment!,
                SpaceType = r.SpaceType,
                VenueName = r.VenueName
            })
            .ToList();
    }

    public async Task<VenueReviewsViewModel> GetVenuePanelAsync(Guid venueId, int? rating, int page)
    {
        var reviews = db.VenueReviews.Where(r => r.VenueId == venueId);

        var filtered = rating is >= 1 and <= 5 ? reviews.Where(r => r.Rating == rating) : reviews;
        var totalCount = await filtered.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var query = filtered
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize);

        return new VenueReviewsViewModel
        {
            Summary = await GetVenueSummaryAsync(venueId),
            StarCounts = await GetStarCountsAsync(venueId),
            Rating = rating is >= 1 and <= 5 ? rating : null,
            Items = await ToItemsAsync(query),
            Page = page,
            TotalPages = totalPages
        };
    }

    public async Task<AdminReviewIndexViewModel> GetAdminListAsync(string? query, int? rating, int page)
    {
        var reviews = db.VenueReviews.AsQueryable();

        query = string.IsNullOrWhiteSpace(query) ? null : query.Trim();
        if (query is not null)
        {
            var text = $"%{query}%";
            reviews = reviews.Where(r => EF.Functions.ILike(r.Venue.Name, text)
                || EF.Functions.ILike(r.User.FirstName + " " + r.User.LastName, text)
                || EF.Functions.ILike(r.User.Email, text));
        }

        if (rating is >= 1 and <= 5)
        {
            reviews = reviews.Where(r => r.Rating == rating);
        }
        else
        {
            rating = null;
        }

        var totalCount = await reviews.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var pageQuery = reviews
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize);

        return new AdminReviewIndexViewModel
        {
            Query = query,
            Rating = rating,
            TotalCount = totalCount,
            Items = await ToItemsAsync(pageQuery),
            Page = page,
            TotalPages = totalPages
        };
    }

    public async Task<ServiceResult> DeleteAsync(Guid reviewId)
    {
        var deleted = await db.VenueReviews.Where(r => r.Id == reviewId).ExecuteDeleteAsync();
        if (deleted == 0)
        {
            return ServiceResult.Fail("Review not found.");
        }

        return ServiceResult.Success();
    }

    private static async Task<List<VenueReviewItemViewModel>> ToItemsAsync(IQueryable<VenueReview> query)
    {
        var reviews = await query
            .Select(r => new
            {
                r.Id,
                r.VenueId,
                VenueName = r.Venue.Name,
                r.User.FirstName,
                r.User.LastName,
                r.User.Email,
                SpaceType = r.Booking.Space.Type,
                r.Rating,
                r.Comment,
                r.CreatedAt
            })
            .ToListAsync();

        return reviews.Select(r => new VenueReviewItemViewModel
        {
            Id = r.Id,
            VenueId = r.VenueId,
            VenueName = r.VenueName,
            CustomerName = r.FirstName + " " + r.LastName,
            CustomerEmail = r.Email,
            SpaceType = r.SpaceType,
            Rating = r.Rating,
            Comment = r.Comment,
            CreatedAt = TurkeyTime.ToLocal(r.CreatedAt)
        }).ToList();
    }
}
