using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ptp.Data.Entities;

namespace Ptp.Data.Configurations {
    public sealed class JourneyPlaceConfiguration : IEntityTypeConfiguration<JourneyPlace> {
        #region Methods

        public void Configure(EntityTypeBuilder<JourneyPlace> builder) {
            builder.ToTable("JourneyPlaces");

            builder.HasKey(journeyPlace => new {
                journeyPlace.JourneyId,
                journeyPlace.PlaceId
            });

            builder.HasOne(journeyPlace => journeyPlace.Journey)
                .WithMany(journey => journey.JourneyPlaces)
                .HasForeignKey(journeyPlace => journeyPlace.JourneyId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(journeyPlace => journeyPlace.Place)
                .WithMany(place => place.JourneyPlaces)
                .HasForeignKey(journeyPlace => journeyPlace.PlaceId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        #endregion Methods
    }
}
