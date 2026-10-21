using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoWorkingHub.Data.Configurations;

public class KioskDeviceConfiguration : IEntityTypeConfiguration<KioskDevice>
{
    public void Configure(EntityTypeBuilder<KioskDevice> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.PairingCodeHash).HasMaxLength(255);
        builder.Property(x => x.DeviceKeyHash).HasMaxLength(255);
    }
}
