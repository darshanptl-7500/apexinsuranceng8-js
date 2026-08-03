using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Apex.Infrastructure.Persistence.Configurations;

public sealed class HealthProbeEntityConfiguration : IEntityTypeConfiguration<HealthProbeEntity>
{
    public void Configure(EntityTypeBuilder<HealthProbeEntity> builder)
    {
        builder.ToTable("HealthProbe", schema: "apex");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CreatedUtc).IsRequired();
    }
}
