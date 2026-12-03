using InsightFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InsightFlow.Infrastructure.Persistence.Configurations;

public sealed class AnomalyEventConfiguration : IEntityTypeConfiguration<AnomalyEvent>
{
    public void Configure(EntityTypeBuilder<AnomalyEvent> builder)
    {
        builder.ToTable("anomaly_events");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Metric).IsRequired().HasMaxLength(100);
        builder.Property(a => a.AnomalyType).IsRequired().HasMaxLength(120);
        builder.Property(a => a.Period).IsRequired().HasMaxLength(64);
        builder.Property(a => a.Detector).IsRequired().HasMaxLength(100);
        builder.Property(a => a.Explanation).IsRequired().HasMaxLength(500);

        builder.HasIndex(a => new { a.WorkspaceId, a.DatasetId, a.CreatedAtUtc });

        builder.HasOne(a => a.Workspace).WithMany().HasForeignKey(a => a.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(a => a.Dataset).WithMany().HasForeignKey(a => a.DatasetId).OnDelete(DeleteBehavior.Cascade);
    }
}
