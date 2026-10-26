using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.ViewModels.PaymentMethods;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Payments;

public class PaymentMethodService(AppDbContext db, IPaymentProvider paymentProvider) : IPaymentMethodService
{
    public const int MaxCards = 5;

    private const string NotFound = "Card not found.";

    public async Task<PaymentMethodsIndexViewModel> GetMineAsync(Guid userId)
    {
        var cards = await db.PaymentMethods
            .Where(p => p.UserId == userId && !p.IsDeleted)
            .OrderByDescending(p => p.IsDefault)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();

        return new PaymentMethodsIndexViewModel
        {
            MaxCards = MaxCards,
            Cards = cards.Select(p => new PaymentCardViewModel
            {
                Id = p.Id,
                Brand = p.Brand,
                Last4 = p.Last4,
                ExpMonth = p.ExpMonth,
                ExpYear = p.ExpYear,
                HolderName = p.HolderName,
                IsDefault = p.IsDefault,
                IsExpired = CardExpiry.IsExpired(p.ExpMonth, p.ExpYear)
            }).ToList()
        };
    }

    public async Task<ServiceResult> AddAsync(Guid userId, AddCardViewModel model)
    {
        if (await IsAdminAsync(userId))
        {
            return ServiceResult.Fail("An admin account can't save cards.");
        }

        var cards = await db.PaymentMethods
            .Where(p => p.UserId == userId && !p.IsDeleted)
            .ToListAsync();

        if (cards.Count >= MaxCards)
        {
            return ServiceResult.Fail($"You can save at most {MaxCards} cards.");
        }

        // MM/YY
        var parts = model.Expiry.Replace(" ", "").Split('/');
        var expMonth = int.Parse(parts[0]);
        var expYear = 2000 + int.Parse(parts[1]);

        var result = await paymentProvider.TokenizeAsync(model.CardNumber, expMonth, expYear, model.Cvc);
        if (!result.Succeeded)
        {
            return ServiceResult.Fail(result.Error!);
        }

        var isSaved = cards.Any(p => p.Brand == result.Brand && p.Last4 == result.Last4
            && p.ExpMonth == expMonth && p.ExpYear == expYear);
        if (isSaved)
        {
            return ServiceResult.Fail("This card is already saved.");
        }

        // The first card is always the default
        var makeDefault = model.MakeDefault || cards.Count == 0;
        if (makeDefault)
        {
            cards.ForEach(p => p.IsDefault = false);
        }

        db.PaymentMethods.Add(new PaymentMethod
        {
            UserId = userId,
            ProviderToken = result.Token!,
            Brand = result.Brand!,
            Last4 = result.Last4!,
            ExpMonth = expMonth,
            ExpYear = expYear,
            HolderName = model.HolderName.Trim(),
            IsDefault = makeDefault
        });

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetDefaultAsync(Guid userId, Guid cardId)
    {
        var cards = await db.PaymentMethods
            .Where(p => p.UserId == userId && !p.IsDeleted)
            .ToListAsync();

        var card = cards.FirstOrDefault(p => p.Id == cardId);
        if (card is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        if (CardExpiry.IsExpired(card.ExpMonth, card.ExpYear))
        {
            return ServiceResult.Fail("An expired card can't be the default.");
        }

        cards.ForEach(p => p.IsDefault = p.Id == cardId);
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(Guid userId, Guid cardId)
    {
        var cards = await db.PaymentMethods
            .Where(p => p.UserId == userId && !p.IsDeleted)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        var card = cards.FirstOrDefault(p => p.Id == cardId);
        if (card is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        // Kept for old payments
        card.IsDeleted = true;

        if (card.IsDefault)
        {
            card.IsDefault = false;
            var next = cards.FirstOrDefault(p => p.Id != cardId && !CardExpiry.IsExpired(p.ExpMonth, p.ExpYear));
            if (next is not null)
            {
                next.IsDefault = true;
            }
        }

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    private Task<bool> IsAdminAsync(Guid userId)
    {
        return db.Users.AnyAsync(u => u.Id == userId && u.IsSystemAdmin);
    }
}
