using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ptp.Common.Constants;
using Ptp.Data.Entities;

namespace Ptp.Data.Configurations {
    public sealed class CountryConfiguration : IEntityTypeConfiguration<Country> {
        #region Methods

        public void Configure(EntityTypeBuilder<Country> builder) {
            builder.ToTable("Countries");

            builder.HasKey(country => country.Id);

            builder.Property(country => country.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();

            builder.Property(country => country.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            builder.Property(country => country.UpdatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            builder.Property(country => country.Code)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_COUNTRY_CODE_LENGTH);

            builder.Property(country => country.NameEn)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_COUNTRY_NAME_LENGTH);

            builder.Property(country => country.NameFr)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_COUNTRY_NAME_LENGTH);

            builder.Property(country => country.FlagCode)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_COUNTRY_CODE_LENGTH);

            builder.HasIndex(country => country.Code)
                .IsUnique();

            builder.HasIndex(country => country.NameEn);
            builder.HasIndex(country => country.NameFr);
        }

        #endregion Methods
    }
}
