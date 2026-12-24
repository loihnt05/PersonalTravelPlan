using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ptp.Common.Constants;
using Ptp.Data.Entities;

namespace Ptp.Data.Configurations {
    public sealed class JourneyConfiguration : IEntityTypeConfiguration<Journey> {
        #region Methods

        public void Configure(EntityTypeBuilder<Journey> builder) {
            builder.ToTable("Journeys", tableBuilder => {
                tableBuilder.HasCheckConstraint(
                    "CK_Journeys_EndDate",
                    "EndDate IS NULL OR EndDate > StartDate");
                tableBuilder.HasCheckConstraint(
                    "CK_Journeys_DurationDay",
                    "DurationDay IS NULL OR DurationDay > 0");
                tableBuilder.HasCheckConstraint(
                    "CK_Journeys_DurationNight",
                    "DurationNight IS NULL OR DurationNight > 0");
                tableBuilder.HasCheckConstraint(
                    "CK_Journeys_Amount",
                    "Amount IS NULL OR Amount >= 0");
            });

            builder.HasKey(journey => journey.Id);

            builder.Property(journey => journey.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();

            builder.Property(journey => journey.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            builder.Property(journey => journey.UpdatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            builder.Property(journey => journey.Name)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_NAME_LENGTH);

            builder.Property(journey => journey.Description)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_DESCRIPTION_LENGTH);

            builder.Property(journey => journey.StartDate)
                .IsRequired()
                .HasColumnType("date");

            builder.Property(journey => journey.EndDate)
                .HasColumnType("date");

            builder.Property(journey => journey.Amount)
                .HasPrecision(ValidationConstants.AMOUNT_PRECISION, ValidationConstants.AMOUNT_SCALE);

            builder.Property(journey => journey.Status)
                .IsRequired()
                .HasConversion<string>()
                .HasMaxLength(ValidationConstants.MAX_STATUS_LENGTH);

            builder.HasOne(journey => journey.Country)
                .WithMany(country => country.Journeys)
                .HasForeignKey(journey => journey.CountryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(journey => journey.Currency)
                .WithMany(currency => currency.Journeys)
                .HasForeignKey(journey => journey.CurrencyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(journey => journey.StartDate);
            builder.HasIndex(journey => journey.EndDate);
            builder.HasIndex(journey => journey.Amount);
            builder.HasIndex(journey => journey.Status);
            builder.HasIndex(journey => journey.CountryId);
            builder.HasIndex(journey => journey.CurrencyId);
        }

        #endregion Methods
    }
}
