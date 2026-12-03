using InsightFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InsightFlow.Infrastructure.Persistence.Configurations;

public sealed class ForecastRunConfiguration : IEntityTypeConfiguration<ForecastRun>
{
    public void Configure(EntityTypeBuilder<ForecastRun> builder)
    {
        builder.ToTable("forecast_runs");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.Metric).IsRequired().HasMaxLength(64);
        builder.Property(f => f.ModelUsed).IsRequired().HasMaxLength(100);
        builder.Property(f => f.Engine).IsRequired().HasMaxLength(100);
        builder.Property(f => f.HistoricalJson).IsRequired().HasColumnType("jsonb");
        builder.Property(f => f.PredictionsJson).IsRequired().HasColumnType("jsonb");
        builder.Property(f => f.Disclaimer).IsRequired().HasMaxLength(500);

        builder.HasIndex(f => new { f.WorkspaceId, f.DatasetId, f.CreatedAtUtc });

        builder.HasOne(f => f.Workspace).WithMany().HasForeignKey(f => f.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(f => f.Dataset).WithMany().HasForeignKey(f => f.DatasetId).OnDelete(DeleteBehavior.Cascade);
    }
}
