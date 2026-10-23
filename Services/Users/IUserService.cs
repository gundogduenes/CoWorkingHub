using CoWorkingHub.ViewModels.Account;

namespace CoWorkingHub.Services.Users;

public interface IUserService
{
    Task<ProfileViewModel?> GetProfileAsync(Guid userId);

    Task<ServiceResult> UpdateProfileAsync(Guid userId, ProfileViewModel model);

    // Soft delete: only DeletedAt is set, past bookings and payments are kept.
    Task<ServiceResult> DeleteAccountAsync(Guid userId);
}
