using InsightFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InsightFlow.Infrastructure.Persistence.Configurations;

public sealed class DatasetRowConfiguration : IEntityTypeConfiguration<DatasetRow>
{
    public void Configure(EntityTypeBuilder<DatasetRow> builder)
    {
        builder.ToTable("dataset_rows");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.DataJson)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.HasIndex(r => new { r.DatasetId, r.RowIndex })
            .IsUnique();

        builder.HasOne(r => r.Dataset)
            .WithMany(d => d.Rows)
            .HasForeignKey(r => r.DatasetId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
