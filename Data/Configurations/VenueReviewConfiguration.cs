using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoWorkingHub.Data.Configurations;

public class VenueReviewConfiguration : IEntityTypeConfiguration<VenueReview>
{
    public void Configure(EntityTypeBuilder<VenueReview> builder)
    {
        builder.Property(x => x.Comment).HasMaxLength(1000);

        // One review per booking
        builder.HasIndex(x => x.BookingId).IsUnique();
        builder.HasIndex(x => x.VenueId);
    }
}
