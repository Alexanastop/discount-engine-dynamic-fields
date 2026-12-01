using Infrastructure.Pricing.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Pricing.Persistence.Configurations;

internal sealed class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        DiscountColumns.Configure(builder, "Coupons");
        builder.Property(x => x.Code).HasMaxLength(50).IsUnicode(false);
        builder.ToTable(t => t.HasCheckConstraint("CK_Coupons_Validity", "[ValidTo] > [ValidFrom]"));

        // A code is unique within a tenant; also the index for the coupon lookup.
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
    }
}
