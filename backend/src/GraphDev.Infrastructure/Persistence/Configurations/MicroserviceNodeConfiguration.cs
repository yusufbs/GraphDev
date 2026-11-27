using GraphDev.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GraphDev.Infrastructure.Persistence.Configurations;

public class MicroserviceNodeConfiguration : IEntityTypeConfiguration<MicroserviceNode>
{
    public void Configure(EntityTypeBuilder<MicroserviceNode> builder)
    {
        builder.ToTable("MicroserviceNodes");

        builder.HasKey(e => e.ServiceId);

        builder.Property(e => e.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.HasIndex(e => e.Name)
            .IsUnique();

        builder.Property(e => e.Description)
            .HasMaxLength(1000);

        builder.Property(e => e.OwnerTeam)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(e => e.OwnerTeam);

        builder.Property(e => e.LanguageOrFramework)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.Environment)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(e => e.CreatedAt)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(e => e.UpdatedAt)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.HasMany(e => e.Endpoints)
            .WithOne(ep => ep.Service)
            .HasForeignKey(ep => ep.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.OutgoingDependencies)
            .WithOne(d => d.SourceService)
            .HasForeignKey(d => d.SourceServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(e => e.IncomingDependencies)
            .WithOne(d => d.TargetService)
            .HasForeignKey(d => d.TargetServiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
