namespace NewsHub.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NewsHub.Domain.Entities;

public class ArticleTagConfiguration : IEntityTypeConfiguration<ArticleTag>
{
    public void Configure(EntityTypeBuilder<ArticleTag> builder)
    {
        builder.ToTable("article_tags");

        builder.HasKey(at => new { at.ArticleId, at.TagId });

        builder.Property(at => at.ArticleId)
            .HasColumnName("article_id");

        builder.Property(at => at.TagId)
            .HasColumnName("tag_id");

        builder.Property(at => at.IsAiAssigned)
            .HasColumnName("is_ai_assigned")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(at => at.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasIndex(at => at.TagId)
            .HasDatabaseName("ix_article_tags_tag_id");

        builder.HasOne(at => at.Article)
            .WithMany(a => a.ArticleTags)
            .HasForeignKey(at => at.ArticleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(at => at.Tag)
            .WithMany(t => t.ArticleTags)
            .HasForeignKey(at => at.TagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
