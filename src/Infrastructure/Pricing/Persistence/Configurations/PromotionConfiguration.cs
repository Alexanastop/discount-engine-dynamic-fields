using Infrastructure.Pricing.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Pricing.Persistence.Configurations;

internal sealed class PromotionConfiguration : IEntityTypeConfiguration<Promotion>
{
    public void Configure(EntityTypeBuilder<Promotion> builder)
    {
        DiscountColumns.Configure(builder, "Promotions");
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.ToTable(t => t.HasCheckConstraint("CK_Promotions_Validity", "[ValidTo] > [ValidFrom]"));
        builder.HasIndex(x => new { x.TenantId, x.IsActive, x.ValidFrom });
    }
}
