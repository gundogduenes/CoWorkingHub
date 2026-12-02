using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoWorkingHub.Data.Configurations;

public class BookingActivityConfiguration : IEntityTypeConfiguration<BookingActivity>
{
    public void Configure(EntityTypeBuilder<BookingActivity> builder)
    {
        builder.Property(x => x.Note).HasMaxLength(200);
        builder.HasIndex(x => x.BookingId);
    }
}
