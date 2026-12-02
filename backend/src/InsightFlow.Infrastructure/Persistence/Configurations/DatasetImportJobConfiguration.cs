using InsightFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InsightFlow.Infrastructure.Persistence.Configurations;

public sealed class DatasetImportJobConfiguration : IEntityTypeConfiguration<DatasetImportJob>
{
    public void Configure(EntityTypeBuilder<DatasetImportJob> builder)
    {
        builder.ToTable("dataset_import_jobs");

        builder.HasKey(j => j.Id);

        builder.Property(j => j.ErrorMessage)
            .HasMaxLength(500);

        builder.HasIndex(j => new { j.DatasetId, j.StartedAtUtc });

        builder.HasOne(j => j.Dataset)
            .WithMany(d => d.ImportJobs)
            .HasForeignKey(j => j.DatasetId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
