using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Services.Subscriptions;

// Status groups for queries; EF turns Contains into SQL IN
public static class SubscriptionStatuses
{
    // In use now: active, or in the grace period after a failed renewal
    public static readonly IReadOnlyList<SubscriptionStatus> Running = [SubscriptionStatus.Active, SubscriptionStatus.GracePeriod];

    // Still holds its desks and offices: running, or starting later
    public static readonly IReadOnlyList<SubscriptionStatus> Holding = [SubscriptionStatus.Active, SubscriptionStatus.GracePeriod, SubscriptionStatus.Scheduled];
}
