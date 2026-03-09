using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Infrastructure.Persistence.Configurations;

public class UserTenantProductConfiguration : IEntityTypeConfiguration<UserTenantProduct>
{
    public void Configure(EntityTypeBuilder<UserTenantProduct> builder)
    {
        builder.HasKey(utp => utp.Id);
        builder.HasIndex(utp => new { utp.UserId, utp.TenantProductId, utp.AccessContext }).IsUnique();
        builder.Property(utp => utp.AccessContext).HasMaxLength(50).IsRequired();
        builder.ToTable("user_tenant_products");
    }
}
