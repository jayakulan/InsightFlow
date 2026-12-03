using InsightFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InsightFlow.Infrastructure.Persistence.Configurations;

public sealed class ReportJobConfiguration : IEntityTypeConfiguration<ReportJob>
{
    public void Configure(EntityTypeBuilder<ReportJob> builder)
    {
        builder.ToTable("report_jobs");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Title).IsRequired().HasMaxLength(180);
        builder.Property(r => r.ProgressMessage).HasMaxLength(300);
        builder.Property(r => r.RecommendationsJson).HasColumnType("jsonb");
        builder.Property(r => r.PdfStorageKey).HasMaxLength(400);
        builder.Property(r => r.ExcelStorageKey).HasMaxLength(400);
        builder.Property(r => r.ErrorMessage).HasMaxLength(500);

        builder.HasIndex(r => new { r.WorkspaceId, r.CreatedAtUtc });

        builder.HasOne(r => r.Workspace).WithMany().HasForeignKey(r => r.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(r => r.Dataset).WithMany().HasForeignKey(r => r.DatasetId).OnDelete(DeleteBehavior.Cascade);
    }
}
