using GraphDev.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GraphDev.Infrastructure.Persistence.Configurations;

public class DependencyEdgeConfiguration : IEntityTypeConfiguration<DependencyEdge>
{
    public void Configure(EntityTypeBuilder<DependencyEdge> builder)
    {
        builder.ToTable("DependencyEdges");

        builder.HasKey(e => e.DependencyId);

        builder.Property(e => e.CommunicationType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(e => e.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(e => e.CreatedAt)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(e => e.UpdatedAt)
            .HasColumnType("datetime2")
            .IsRequired();

        // Foreign keys and relationships
        builder.HasOne(e => e.SourceService)
            .WithMany(s => s.OutgoingDependencies)
            .HasForeignKey(e => e.SourceServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.TargetService)
            .WithMany(s => s.IncomingDependencies)
            .HasForeignKey(e => e.TargetServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.SourceEndpoint)
            .WithMany(ep => ep.DependentEdges)
            .HasForeignKey(e => e.SourceEndpointId)
            .OnDelete(DeleteBehavior.SetNull);

        // Required indexes for fast topological traversal & impact analysis
        builder.HasIndex(e => e.SourceServiceId)
            .HasDatabaseName("IX_DependencyEdges_SourceServiceId");

        builder.HasIndex(e => e.TargetServiceId)
            .HasDatabaseName("IX_DependencyEdges_TargetServiceId");

        builder.HasIndex(e => new { e.SourceServiceId, e.TargetServiceId })
            .HasDatabaseName("IX_DependencyEdges_Source_Target");
    }
}
