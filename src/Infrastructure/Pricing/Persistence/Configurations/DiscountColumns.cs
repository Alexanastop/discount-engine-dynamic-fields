using Infrastructure.Pricing.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Pricing.Persistence.Configurations;

/// <summary>
/// Columns and check constraints shared by every stored discount. They reject the data the domain
/// would reject later (a 150% discount, a fixed amount with no currency, fractions of a cent, a
/// currency code that isn't three letters), so it can't be saved in the first place.
/// </summary>
internal static class DiscountColumns
{
    // The enum is stored as text; nameof keeps the constraints in step if a member is renamed.
    private const string Percentage = nameof(DiscountType.Percentage);
    private const string FixedAmount = nameof(DiscountType.FixedAmount);

    public static void Configure<T>(EntityTypeBuilder<T> builder, string table)
        where T : class, IDiscountDefinition
    {
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        builder.Property(x => x.Value).HasPrecision(18, 4);
        builder.Property(x => x.Currency).HasMaxLength(3).IsFixedLength().IsUnicode(false);

        builder.ToTable(table, t =>
        {
            t.HasCheckConstraint($"CK_{table}_Value", $"[Value] > 0 AND ([Type] <> '{Percentage}' OR [Value] <= 100)");
            t.HasCheckConstraint($"CK_{table}_FixedAmountInCents", $"[Type] <> '{FixedAmount}' OR [Value] = ROUND([Value], 2)");
            t.HasCheckConstraint($"CK_{table}_Currency", $"[Type] <> '{FixedAmount}' OR [Currency] IS NOT NULL");
            t.HasCheckConstraint($"CK_{table}_CurrencyCode", "[Currency] IS NULL OR [Currency] LIKE '[A-Z][A-Z][A-Z]'");
        });
    }
}
