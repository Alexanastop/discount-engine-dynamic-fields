using CustomerFields.Domain.Entities;
using CustomerFields.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.CustomerFields.Persistence.Configurations;

internal sealed class CustomerFieldValueChangeConfiguration : IEntityTypeConfiguration<CustomerFieldValueChange>
{
    /// <summary>The name of the key, which also gives the order the changes were recorded in.</summary>
    public const string Id = nameof(Id);

    /// <summary>The shadow foreign key to the value, with the tenant: the customer and the field.</summary>
    public const string CustomerId = nameof(CustomerId);

    /// <inheritdoc cref="CustomerId"/>
    public const string FieldId = nameof(FieldId);

    public void Configure(EntityTypeBuilder<CustomerFieldValueChange> builder)
    {
        builder.ToTable("CustomerFieldValueChanges");
        builder.Property<Guid>(CustomerFieldsDbContext.TenantId);

        // An identity key: the domain has no id for a change, and the key's order is the order the changes
        // were saved in, even when two have the same ChangedAt
        builder.Property<long>(Id);
        builder.HasKey(Id);

        // A snapshot of a text or of an option's label, whichever is longer
        var maxLength = Math.Max(FieldValue.MaxTextLength, FieldOption.MaxLabelLength);
        builder.Property(x => x.OldValue).HasMaxLength(maxLength);
        builder.Property(x => x.NewValue).HasMaxLength(maxLength);
    }
}
