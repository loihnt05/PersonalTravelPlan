using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ptp.Common.Constants;
using Ptp.Data.Entities;

namespace Ptp.Data.Configurations {
    public sealed class PlaceConfiguration : IEntityTypeConfiguration<Place> {
        #region Methods

        public void Configure(EntityTypeBuilder<Place> builder) {
            builder.ToTable("Places");

            builder.HasKey(place => place.Id);

            builder.Property(place => place.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();

            builder.Property(place => place.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            builder.Property(place => place.UpdatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            builder.Property(place => place.NameEn)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_PLACE_NAME_LENGTH);

            builder.Property(place => place.NameFr)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_PLACE_NAME_LENGTH);

            builder.HasOne(place => place.Country)
                .WithMany(country => country.Places)
                .HasForeignKey(place => place.CountryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(place => place.CountryId);
        }

        #endregion Methods
    }
}
