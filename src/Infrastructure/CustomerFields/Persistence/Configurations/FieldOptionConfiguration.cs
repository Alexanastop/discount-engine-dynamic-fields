using CustomerFields.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.CustomerFields.Persistence.Configurations;

internal sealed class FieldOptionConfiguration : IEntityTypeConfiguration<FieldOption>
{
    /// <summary>The shadow foreign key to the option's dropdown; the domain only reaches options through it.</summary>
    public const string FieldId = nameof(FieldId);

    public void Configure(EntityTypeBuilder<FieldOption> builder)
    {
        builder.ToTable("FieldOptions");
        builder.Property<Guid>(CustomerFieldsDbContext.TenantId);
        builder.Property(x => x.Label).HasMaxLength(FieldOption.MaxLabelLength);

        // The domain's rules, kept by the database too: a label appears once in a field (ignoring case,
        // with the usual collation), and each option has its own place in the dropdown
        builder.HasIndex(CustomerFieldsDbContext.TenantId, FieldId, nameof(FieldOption.Label)).IsUnique();
        builder.HasIndex(CustomerFieldsDbContext.TenantId, FieldId, nameof(FieldOption.SortOrder)).IsUnique();

        // What a value's option points to: an option of the value's own field and tenant. The foreign key
        // itself is in the migration, because EF can't map one from a complex type's column.
        builder.HasAlternateKey(CustomerFieldsDbContext.TenantId, FieldId, nameof(FieldOption.Id));
    }
}
