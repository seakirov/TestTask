using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using task.Models;

namespace task.Data.Configurations;

public class OfficeConfiguration : IEntityTypeConfiguration<Office>
{
    public void Configure(EntityTypeBuilder<Office> builder)
    {
        builder.ToTable("offices");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(64);
        builder.Property(x => x.Uuid).HasMaxLength(64);
        builder.Property(x => x.CountryCode).HasMaxLength(8).IsRequired();
        builder.Property(x => x.AddressRegion).HasMaxLength(256);
        builder.Property(x => x.AddressCity).HasMaxLength(256);
        builder.Property(x => x.AddressStreet).HasMaxLength(512);
        builder.Property(x => x.AddressHouseNumber).HasMaxLength(64);
        builder.Property(x => x.WorkTime).HasMaxLength(512).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(256).IsRequired();

        builder.ComplexProperty(
            x => x.Coordinates,
            coordinates =>
            {
                coordinates.Property(y => y.Latitude).HasColumnName("latitude");
                coordinates.Property(y => y.Longitude).HasColumnName("longitude");
            });

        builder.HasMany(x => x.Phones)
            .WithOne(x => x.Office)
            .HasForeignKey(x => x.OfficeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.CityCode);
        builder.HasIndex(x => new { x.AddressCity, x.AddressRegion });
        builder.HasIndex(x => x.Code).IsUnique(false);
    }
}
