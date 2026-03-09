using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Infrastructure.Persistence.Configurations;

public class UserRoleAssignmentConfiguration : IEntityTypeConfiguration<UserRoleAssignment>
{
    public void Configure(EntityTypeBuilder<UserRoleAssignment> builder)
    {
        builder.HasKey(ura => ura.Id);
        builder.HasIndex(ura => new { ura.UserId, ura.RoleId, ura.TenantProductId, ura.AccessContext }).IsUnique();
        builder.Property(ura => ura.AccessContext).HasMaxLength(50).IsRequired();
        builder.ToTable("user_role_assignments");
    }
}
