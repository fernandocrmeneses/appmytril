using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);

        builder.HasQueryFilter(u => u.DeletedAt == null);

        builder.OwnsOne(u => u.Email, e =>
        {
            e.Property(v => v.Value).HasColumnName("email").HasMaxLength(255).IsRequired();
            e.HasIndex(v => v.Value).IsUnique();
        });

        builder.Property(u => u.Status)
               .HasConversion<string>()
               .HasMaxLength(50);

        builder.Property(u => u.Name).HasMaxLength(200).IsRequired();
        builder.Property(u => u.PasswordHash).IsRequired();

        builder.ToTable("users");
    }
}
