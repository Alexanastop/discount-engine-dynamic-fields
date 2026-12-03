using CustomerFields.Domain.Entities;
using CustomerFields.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.CustomerFields.Persistence.Configurations;

/// <summary>
/// One table for every type of field (TPH): the <c>Type</c> column says which class a row is, so EF
/// creates a <see cref="TextboxField"/> or a <see cref="DropdownField"/> when it loads one.
/// </summary>
internal sealed class CustomerFieldConfiguration : IEntityTypeConfiguration<CustomerField>
{
    public void Configure(EntityTypeBuilder<CustomerField> builder)
    {
        builder.ToTable("CustomerFields", t => t.HasCheckConstraint("CK_CustomerFields_Type", "[Type] IN (N'Textbox', N'Dropdown')"));
        builder.Property<Guid>(CustomerFieldsDbContext.TenantId);

        builder.Property(x => x.Name).HasMaxLength(CustomerField.MaxNameLength);

        // Stored as text, so the table reads on its own and a new type can't be confused with a number
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
        builder.HasDiscriminator(x => x.Type)
            .HasValue<TextboxField>(FieldType.Textbox)
            .HasValue<DropdownField>(FieldType.Dropdown);

        // Options and values reference a field together with the tenant, so a row can only point to a field
        // of its own tenant. The key's index also serves lookups by tenant.
        builder.HasAlternateKey(CustomerFieldsDbContext.TenantId, nameof(CustomerField.Id));

        // A name is unique within a tenant; with SQL Server's usual collation, ignoring case, like the domain.
        // The handler checks it first, for a clear message; this catches two requests at the same time.
        builder.HasIndex(CustomerFieldsDbContext.TenantId, nameof(CustomerField.Name)).IsUnique();

        // The aggregate's concurrency token. Every change to the field or to one of its options updates this
        // row (see CustomerFieldsDbContext), so two requests that change the same field at the same time
        // conflict, even when each changes a different option: the second gets a 409 instead of breaking a
        // rule that each checked alone, such as "a dropdown keeps at least one active option".
        builder.Property<byte[]>(CustomerFieldsDbContext.RowVersion).IsRowVersion().IsRequired();
    }
}
