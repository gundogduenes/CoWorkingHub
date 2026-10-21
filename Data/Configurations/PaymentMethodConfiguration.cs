using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoWorkingHub.Data.Configurations;

public class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> builder)
    {
        builder.Property(x => x.ProviderToken).HasMaxLength(255);
        builder.Property(x => x.Brand).HasMaxLength(255);
        builder.Property(x => x.Last4).HasMaxLength(4);
        builder.Property(x => x.HolderName).HasMaxLength(500);

        // A card must belong to either a user or a company, not both
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_PaymentMethods_Owner",
            "(\"UserId\" IS NOT NULL AND \"CompanyId\" IS NULL) OR (\"UserId\" IS NULL AND \"CompanyId\" IS NOT NULL)"));
    }
}
