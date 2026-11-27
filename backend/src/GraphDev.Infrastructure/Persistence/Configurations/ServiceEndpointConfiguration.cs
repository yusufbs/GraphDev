using GraphDev.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GraphDev.Infrastructure.Persistence.Configurations;

public class ServiceEndpointConfiguration : IEntityTypeConfiguration<ServiceEndpoint>
{
    public void Configure(EntityTypeBuilder<ServiceEndpoint> builder)
    {
        builder.ToTable("ServiceEndpoints");

        builder.HasKey(e => e.EndpointId);

        builder.Property(e => e.Path)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(e => e.HttpMethod)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(e => e.SchemaDefinition)
            .HasColumnType("nvarchar(max)");

        builder.Property(e => e.CreatedAt)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(e => e.UpdatedAt)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.HasIndex(e => new { e.ServiceId, e.HttpMethod, e.Path })
            .IsUnique();
    }
}
