using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Infrastructure.Persistence.Configurations;

public class EmailConfirmationConfiguration : IEntityTypeConfiguration<EmailConfirmation>
{
    public void Configure(EntityTypeBuilder<EmailConfirmation> builder)
    {
        builder.HasKey(ec => ec.Id);
        builder.HasIndex(ec => ec.TokenHash).IsUnique();
        builder.Property(ec => ec.TokenHash).HasMaxLength(64).IsRequired();
        builder.ToTable("email_confirmations");
    }
}
