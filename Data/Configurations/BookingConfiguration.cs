using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoWorkingHub.Data.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.Property(x => x.CancelReason).HasMaxLength(255);

        // Two separate relationships to Space: the booked space and the original space it was moved from due to maintenance
        builder.HasOne(x => x.Space).WithMany().HasForeignKey(x => x.SpaceId);
        builder.HasOne(x => x.TransferredFromSpace).WithMany().HasForeignKey(x => x.TransferredFromSpaceId);
    }
}
