using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ptp.Common.Constants;
using Ptp.Data.Entities;

namespace Ptp.Data.Configurations {
    public sealed class CurrencyConfiguration : IEntityTypeConfiguration<Currency> {
        #region Methods

        public void Configure(EntityTypeBuilder<Currency> builder) {
            builder.ToTable("Currencies");

            builder.HasKey(currency => currency.Id);

            builder.Property(currency => currency.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();

            builder.Property(currency => currency.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            builder.Property(currency => currency.UpdatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            builder.Property(currency => currency.Code)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_CURRENCY_CODE_LENGTH);

            builder.Property(currency => currency.NameEn)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_CURRENCY_NAME_LENGTH);

            builder.Property(currency => currency.NameFr)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_CURRENCY_NAME_LENGTH);

            builder.Property(currency => currency.Symbol)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_CURRENCY_SYMBOL_LENGTH);

            builder.HasIndex(currency => currency.Code)
                .IsUnique();
        }

        #endregion Methods
    }
}
