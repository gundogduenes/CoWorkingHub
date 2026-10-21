using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoWorkingHub.Data.Configurations;

public class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.Property(x => x.PackageName).HasMaxLength(100);

        // Points to the previous subscription on renewal or upgrade (self-reference)
        builder.HasOne(x => x.PreviousSubscription).WithMany().HasForeignKey(x => x.PreviousSubscriptionId);
    }
}
