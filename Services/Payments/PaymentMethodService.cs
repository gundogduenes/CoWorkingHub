using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.ViewModels.PaymentMethods;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Payments;

public class PaymentMethodService(AppDbContext db, IPaymentProvider paymentProvider) : IPaymentMethodService
{
    public const int MaxCards = 5;

    private const string NotFound = "Card not found.";

    public Task<PaymentMethodsIndexViewModel> GetMineAsync(Guid userId)
    {
        return GetIndexAsync(UserCards(userId));
    }

    public async Task<(ServiceResult Result, Guid? CardId)> AddAsync(Guid userId, AddCardViewModel model)
    {
        if (await db.Users.AnyAsync(u => u.Id == userId && u.IsSystemAdmin))
        {
            return (ServiceResult.Fail("An admin account can't save cards."), null);
        }

        return await AddCardAsync(UserCards(userId), model, card => card.UserId = userId);
    }

    public Task<ServiceResult> SetDefaultAsync(Guid userId, Guid cardId)
    {
        return SetDefaultCardAsync(UserCards(userId), cardId);
    }

    public Task<ServiceResult> DeleteAsync(Guid userId, Guid cardId)
    {
        return DeleteCardAsync(UserCards(userId), cardId);
    }

    public Task<PaymentMethodsIndexViewModel> GetCompanyCardsAsync(Guid companyId)
    {
        return GetIndexAsync(CompanyCards(companyId));
    }

    public async Task<ServiceResult> AddCompanyCardAsync(Guid companyId, AddCardViewModel model)
    {
        var (result, _) = await AddCardAsync(CompanyCards(companyId), model, card => card.CompanyId = companyId);
        return result;
    }

    public Task<ServiceResult> SetCompanyDefaultAsync(Guid companyId, Guid cardId)
    {
        return SetDefaultCardAsync(CompanyCards(companyId), cardId);
    }

    public Task<ServiceResult> DeleteCompanyCardAsync(Guid companyId, Guid cardId)
    {
        return DeleteCardAsync(CompanyCards(companyId), cardId);
    }

    private IQueryable<PaymentMethod> UserCards(Guid userId)
    {
        return db.PaymentMethods.Where(p => p.UserId == userId && !p.IsDeleted);
    }

    private IQueryable<PaymentMethod> CompanyCards(Guid companyId)
    {
        return db.PaymentMethods.Where(p => p.CompanyId == companyId && !p.IsDeleted);
    }

    private async Task<PaymentMethodsIndexViewModel> GetIndexAsync(IQueryable<PaymentMethod> query)
    {
        var cards = await query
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

    // setOwner links the new card to the user or the company
    private async Task<(ServiceResult Result, Guid? CardId)> AddCardAsync(
        IQueryable<PaymentMethod> query, AddCardViewModel model, Action<PaymentMethod> setOwner)
    {
        var cards = await query.ToListAsync();

        if (cards.Count >= MaxCards)
        {
            return (ServiceResult.Fail($"You can save at most {MaxCards} cards."), null);
        }

        var (expMonth, expYear) = CardExpiry.Parse(model.Expiry);

        var result = await paymentProvider.TokenizeAsync(model.CardNumber, expMonth, expYear, model.Cvc);
        if (!result.Succeeded)
        {
            return (ServiceResult.Fail(result.Error!), null);
        }

        var isSaved = cards.Any(p => p.Brand == result.Brand && p.Last4 == result.Last4
            && p.ExpMonth == expMonth && p.ExpYear == expYear);
        if (isSaved)
        {
            return (ServiceResult.Fail("This card is already saved."), null);
        }

        // The first card is always the default
        var makeDefault = model.MakeDefault || cards.Count == 0;
        if (makeDefault)
        {
            cards.ForEach(p => p.IsDefault = false);
        }

        var card = new PaymentMethod
        {
            ProviderToken = result.Token!,
            Brand = result.Brand!,
            Last4 = result.Last4!,
            ExpMonth = expMonth,
            ExpYear = expYear,
            HolderName = model.HolderName.Trim(),
            IsDefault = makeDefault
        };
        setOwner(card);
        db.PaymentMethods.Add(card);

        await db.SaveChangesAsync();
        return (ServiceResult.Success(), card.Id);
    }

    private async Task<ServiceResult> SetDefaultCardAsync(IQueryable<PaymentMethod> query, Guid cardId)
    {
        var cards = await query.ToListAsync();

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

    private async Task<ServiceResult> DeleteCardAsync(IQueryable<PaymentMethod> query, Guid cardId)
    {
        var cards = await query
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
}
