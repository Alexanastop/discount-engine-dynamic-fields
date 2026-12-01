using Infrastructure.Pricing.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Pricing.Persistence.Configurations;

internal sealed class CustomerPriceListConfiguration : IEntityTypeConfiguration<CustomerPriceList>
{
    public void Configure(EntityTypeBuilder<CustomerPriceList> builder)
    {
        builder.ToTable("CustomerPriceLists");

        // One price list per customer and tenant; also the index for the price list lookup.
        builder.HasIndex(x => new { x.TenantId, x.CustomerId }).IsUnique();

        // The tenant is part of the foreign key: a customer can't be put on another tenant's
        // price list, which the query filter would otherwise hide, silently losing the discount.
        builder.HasOne(x => x.PriceList)
            .WithMany()
            .HasForeignKey(x => new { x.TenantId, x.PriceListId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
