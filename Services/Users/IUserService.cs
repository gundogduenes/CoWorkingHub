using CoWorkingHub.ViewModels.Account;

namespace CoWorkingHub.Services.Users;

public interface IUserService
{
    Task<ProfileViewModel?> GetProfileAsync(Guid userId);

    Task<ServiceResult> UpdateProfileAsync(Guid userId, ProfileViewModel model);

    // The account is not deleted; DeletedAt is set instead (soft delete), so past bookings and payments are kept.
    Task<ServiceResult> DeleteAccountAsync(Guid userId);
}
