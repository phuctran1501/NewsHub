namespace NewsHub.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NewsHub.Domain.Entities;

public class ContactMessageConfiguration : IEntityTypeConfiguration<ContactMessage>
{
    public void Configure(EntityTypeBuilder<ContactMessage> builder)
    {
        builder.ToTable("contact_messages");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .HasColumnName("id");

        builder.Property(c => c.UserId)
            .HasColumnName("user_id");

        builder.Property(c => c.SenderName)
            .HasColumnName("sender_name")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(c => c.SenderEmail)
            .HasColumnName("sender_email")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(c => c.Topic)
            .HasColumnName("topic")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(c => c.Subject)
            .HasColumnName("subject")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(c => c.Message)
            .HasColumnName("message")
            .HasMaxLength(1500)
            .IsRequired();

        builder.Property(c => c.Status)
            .HasColumnName("status")
            .IsRequired();

        builder.Property(c => c.AdminNote)
            .HasColumnName("admin_note")
            .HasMaxLength(500);

        builder.Property(c => c.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(c => c.ResolvedAt)
            .HasColumnName("resolved_at");

        builder.Property(c => c.ResolvedBy)
            .HasColumnName("resolved_by");

        builder.HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(c => new { c.Status, c.CreatedAt });
    }
}
