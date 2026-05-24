using GameLeaderboard.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GameLeaderboard.Infrastructure.Configurations;

public class ScoreConfiguration : IEntityTypeConfiguration<Score>
{
    public void Configure(EntityTypeBuilder<Score> builder)
    {
        builder.HasIndex(s => s.Id);

        builder.Property(s => s.Amount)
            .IsRequired();
        builder.HasIndex(s => s.Amount);

        builder.Property(s => s.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2");
            
        builder.HasIndex(s => s.UserId);

        builder.HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

    }
}