using InsightFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InsightFlow.Infrastructure.Persistence.Configurations;

public sealed class DatasetColumnConfiguration : IEntityTypeConfiguration<DatasetColumn>
{
    public void Configure(EntityTypeBuilder<DatasetColumn> builder)
    {
        builder.ToTable("dataset_columns");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.NormalizedName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.SampleValuesJson)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.HasIndex(c => new { c.DatasetId, c.ColumnIndex })
            .IsUnique();

        builder.HasOne(c => c.Dataset)
            .WithMany(d => d.Columns)
            .HasForeignKey(c => c.DatasetId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
