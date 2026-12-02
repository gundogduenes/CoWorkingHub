using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoWorkingHub.Data.Configurations;

public class PackagePriceConfiguration : IEntityTypeConfiguration<PackagePrice>
{
    public void Configure(EntityTypeBuilder<PackagePrice> builder)
    {
        // A month option can be added once per package
        builder.HasIndex(x => new { x.PackageId, x.Months }).IsUnique();

        builder.HasOne(x => x.Package)
            .WithMany(x => x.Prices)
            .HasForeignKey(x => x.PackageId);
    }
}
