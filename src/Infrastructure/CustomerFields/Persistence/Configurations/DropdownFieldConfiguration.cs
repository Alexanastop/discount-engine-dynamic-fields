using CustomerFields.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.CustomerFields.Persistence.Configurations;

internal sealed class DropdownFieldConfiguration : IEntityTypeConfiguration<DropdownField>
{
    public void Configure(EntityTypeBuilder<DropdownField> builder)
    {
        builder.HasMany(x => x.Options)
            .WithOne()
            .HasForeignKey(CustomerFieldsDbContext.TenantId, FieldOptionConfiguration.FieldId)
            .HasPrincipalKey(CustomerFieldsDbContext.TenantId, nameof(DropdownField.Id))
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // The domain's rules need the options, so a dropdown never loads without them
        builder.Navigation(x => x.Options).AutoInclude();
    }
}
