using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoWorkingHub.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(x => x.FirstName).HasMaxLength(100);
        builder.Property(x => x.LastName).HasMaxLength(100);
        builder.Property(x => x.Email).HasMaxLength(200);
        builder.Property(x => x.PasswordHash).HasMaxLength(255);
        builder.Property(x => x.Phone).HasMaxLength(100);
        builder.Property(x => x.AuthVersion).HasDefaultValue(1);

        // Emails are saved normalized, so one account per address
        builder.HasIndex(x => x.Email).IsUnique();
    }
}
