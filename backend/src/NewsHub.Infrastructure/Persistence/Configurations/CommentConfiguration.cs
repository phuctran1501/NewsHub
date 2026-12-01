namespace NewsHub.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;

public class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.ToTable("comments");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .HasColumnName("id");

        builder.Property(c => c.ArticleId)
            .HasColumnName("article_id")
            .IsRequired();

        builder.Property(c => c.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(c => c.ParentCommentId)
            .HasColumnName("parent_comment_id");

        builder.Property(c => c.Content)
            .HasColumnName("content")
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(c => c.Status)
            .HasColumnName("status")
            .HasDefaultValue(CommentStatus.Visible)
            .HasSentinel((CommentStatus)0)
            .IsRequired();

        builder.Property(c => c.ModerationReason)
            .HasColumnName("moderation_reason")
            .HasMaxLength(300);

        builder.Property(c => c.ReportCount)
            .HasColumnName("report_count")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(c => c.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(c => c.UpdatedAt)
            .HasColumnName("updated_at");

        builder.HasIndex(c => new { c.ArticleId, c.ParentCommentId, c.CreatedAt })
            .IsDescending(false, false, true)
            .HasDatabaseName("ix_comments_article_parent_created");

        builder.HasIndex(c => new { c.Status, c.ReportCount, c.CreatedAt })
            .IsDescending(false, true, true)
            .HasDatabaseName("ix_comments_moderation_queue");

        builder.HasOne(c => c.Article)
            .WithMany(a => a.Comments)
            .HasForeignKey(c => c.ArticleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(c => c.ParentComment)
            .WithMany(c => c.Replies)
            .HasForeignKey(c => c.ParentCommentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
