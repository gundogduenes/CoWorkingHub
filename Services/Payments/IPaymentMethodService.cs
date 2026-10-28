using CoWorkingHub.ViewModels.PaymentMethods;

namespace CoWorkingHub.Services.Payments;

// Saved cards of a user
public interface IPaymentMethodService
{
    Task<PaymentMethodsIndexViewModel> GetMineAsync(Guid userId);

    Task<(ServiceResult Result, Guid? CardId)> AddAsync(Guid userId, AddCardViewModel model);

    Task<ServiceResult> SetDefaultAsync(Guid userId, Guid cardId);

    Task<ServiceResult> DeleteAsync(Guid userId, Guid cardId);
}
