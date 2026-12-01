using Infrastructure.Pricing.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Pricing.Persistence.Configurations;

internal sealed class PriceListDiscountConfiguration : IEntityTypeConfiguration<PriceListDiscount>
{
    public void Configure(EntityTypeBuilder<PriceListDiscount> builder)
    {
        DiscountColumns.Configure(builder, "PriceListDiscounts");
        builder.Property(x => x.Name).HasMaxLength(200);

        // Unique, so the order of a price list's discounts is always defined: with a tie, 10 EUR
        // then 50% and 50% then 10 EUR give different prices. Also the index for the provider's query.
        builder.HasIndex(x => new { x.TenantId, x.PriceListId, x.SortOrder }).IsUnique();
    }
}
