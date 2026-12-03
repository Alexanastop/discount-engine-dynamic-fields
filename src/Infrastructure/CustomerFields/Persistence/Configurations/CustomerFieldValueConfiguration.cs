using CustomerFields.Domain.Entities;
using CustomerFields.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.CustomerFields.Persistence.Configurations;

internal sealed class CustomerFieldValueConfiguration : IEntityTypeConfiguration<CustomerFieldValue>
{
    public void Configure(EntityTypeBuilder<CustomerFieldValue> builder)
    {
        // A text and an option together would break FieldValue's rule; the domain can't build one, and
        // this stops a row written any other way
        builder.ToTable("CustomerFieldValues", t => t.HasCheckConstraint(
            "CK_CustomerFieldValues_TextOrOption", "[Text] IS NULL OR [OptionId] IS NULL"));

        builder.Property<Guid>(CustomerFieldsDbContext.TenantId);

        // One value per customer and field; the tenant comes first, because customer ids come from the ERP
        // and the same id can exist in two tenants. The key's index serves a customer's profile.
        builder.HasKey(CustomerFieldsDbContext.TenantId, nameof(CustomerFieldValue.CustomerId), nameof(CustomerFieldValue.FieldId));

        builder.HasOne<CustomerField>()
            .WithMany()
            .HasForeignKey(CustomerFieldsDbContext.TenantId, nameof(CustomerFieldValue.FieldId))
            .HasPrincipalKey(CustomerFieldsDbContext.TenantId, nameof(CustomerField.Id))
            .OnDelete(DeleteBehavior.Restrict);

        // FieldValue is a value object: its two properties are two columns of this row
        builder.ComplexProperty(x => x.Value, value =>
        {
            value.Property(x => x.Text).HasColumnName("Text").HasMaxLength(FieldValue.MaxTextLength);
            value.Property(x => x.OptionId).HasColumnName("OptionId");
        });

        // Two requests that change the same value at the same time: the second finds another rowversion
        // and fails, instead of overwriting the first and leaving a history that skips a step
        builder.Property<byte[]>(CustomerFieldsDbContext.RowVersion).IsRowVersion().IsRequired();

        builder.HasMany(x => x.History)
            .WithOne()
            .HasForeignKey(
                CustomerFieldsDbContext.TenantId,
                CustomerFieldValueChangeConfiguration.CustomerId,
                CustomerFieldValueChangeConfiguration.FieldId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
