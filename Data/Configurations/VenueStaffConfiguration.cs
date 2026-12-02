using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoWorkingHub.Data.Configurations;

public class VenueStaffConfiguration : IEntityTypeConfiguration<VenueStaff>
{
    public void Configure(EntityTypeBuilder<VenueStaff> builder)
    {
        // One staff row per user and venue
        builder.HasIndex(x => new { x.VenueId, x.UserId }).IsUnique();
    }
}
