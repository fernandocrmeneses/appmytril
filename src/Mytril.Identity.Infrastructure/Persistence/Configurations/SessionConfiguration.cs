using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Infrastructure.Persistence.Configurations;

public class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.HasKey(s => s.Id);
        builder.HasIndex(s => s.RefreshTokenHash).IsUnique();

        builder.OwnsOne(s => s.AccessContext, a =>
        {
            a.Property(v => v.Value).HasColumnName("access_context").HasMaxLength(50).IsRequired();
        });

        builder.Property(s => s.IpAddress).HasMaxLength(50);
        builder.Property(s => s.UserAgent).HasMaxLength(500);

        builder.ToTable("sessions");
    }
}
