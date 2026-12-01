using Infrastructure.Pricing.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Pricing.Persistence.Configurations;

internal sealed class PriceListConfiguration : IEntityTypeConfiguration<PriceList>
{
    public void Configure(EntityTypeBuilder<PriceList> builder)
    {
        builder.ToTable("PriceLists");
        builder.Property(x => x.Name).HasMaxLength(200);

        // Other tables reference a price list together with the tenant, so a row can only point
        // to a price list of its own tenant. The key's index also serves lookups by tenant.
        builder.HasAlternateKey(x => new { x.TenantId, x.Id });

        builder.HasMany(x => x.Discounts)
            .WithOne()
            .HasForeignKey(x => new { x.TenantId, x.PriceListId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
