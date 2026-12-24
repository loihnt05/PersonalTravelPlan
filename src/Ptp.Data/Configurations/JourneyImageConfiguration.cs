using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ptp.Common.Constants;
using Ptp.Data.Entities;

namespace Ptp.Data.Configurations {
    public sealed class JourneyImageConfiguration : IEntityTypeConfiguration<JourneyImage> {
        #region Methods

        public void Configure(EntityTypeBuilder<JourneyImage> builder) {
            builder.ToTable("JourneyImages", tableBuilder => {
                tableBuilder.HasCheckConstraint(
                    "CK_JourneyImages_FileSize",
                    "FileSize > 0");
                tableBuilder.HasCheckConstraint(
                    "CK_JourneyImages_DisplayOrder",
                    "DisplayOrder >= 0");
            });

            builder.HasKey(image => image.Id);

            builder.Property(image => image.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();

            builder.Property(image => image.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            builder.Property(image => image.UpdatedAt)
                .IsRequired()
                .HasColumnType("datetime2")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            builder.Property(image => image.OriginalFileName)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_FILE_NAME_LENGTH);

            builder.Property(image => image.StoredFileName)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_FILE_NAME_LENGTH);

            builder.Property(image => image.ContentType)
                .IsRequired()
                .HasMaxLength(ValidationConstants.MAX_CONTENT_TYPE_LENGTH);

            builder.Property(image => image.FileSize)
                .IsRequired();

            builder.Property(image => image.DisplayOrder)
                .IsRequired();

            builder.HasOne(image => image.Journey)
                .WithMany(journey => journey.Images)
                .HasForeignKey(image => image.JourneyId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(image => new {
                image.JourneyId,
                image.DisplayOrder
            });

            builder.HasIndex(image => image.StoredFileName)
                .IsUnique();
        }

        #endregion Methods
    }
}
