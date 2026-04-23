using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using task.Models;

namespace task.Data.Configurations;

public class PhoneConfiguration : IEntityTypeConfiguration<Phone>
{
    public void Configure(EntityTypeBuilder<Phone> builder)
    {
        builder.ToTable("phones");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.PhoneNumber).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Additional).HasMaxLength(256);

        builder.HasIndex(x => x.OfficeId);
    }
}
