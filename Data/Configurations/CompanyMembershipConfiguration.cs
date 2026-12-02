using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoWorkingHub.Data.Configurations;

public class CompanyMembershipConfiguration : IEntityTypeConfiguration<CompanyMembership>
{
    public void Configure(EntityTypeBuilder<CompanyMembership> builder)
    {
        // A user can be in only one company at a time; ended memberships are kept as history
        builder.HasIndex(x => x.UserId).IsUnique().HasFilter("\"EndedAt\" IS NULL");
    }
}
