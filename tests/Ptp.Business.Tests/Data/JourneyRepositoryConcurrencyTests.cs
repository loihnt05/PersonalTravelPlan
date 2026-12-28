using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using NUnit.Framework;
using Ptp.Common.Enums;
using Ptp.Data.Context;
using Ptp.Data.Entities;
using Ptp.Data.Repositories;

namespace Ptp.Business.Tests.Data {
    [TestFixture]
    public sealed class JourneyRepositoryConcurrencyTests {
        #region Fields

        private static readonly byte[] s_rowVersionV1 = new byte[] { 0, 0, 0, 0, 0, 0, 0, 1 };
        private static readonly byte[] s_rowVersionV2 = new byte[] { 0, 0, 0, 0, 0, 0, 0, 2 };

        #endregion Fields

        #region Methods

        [Test]
        public void RowVersionMetadata_ConfiguredWithIsRowVersion_EnablesConcurrencyTokenAndIgnoresSaveWrites() {
            using PtpDbContext dbContext = CreateDbContext();

            IEntityType? entityType = dbContext.Model.FindEntityType(typeof(Journey));
            IProperty? rowVersionProperty = entityType?.FindProperty(nameof(Journey.RowVersion));

            Assert.That(rowVersionProperty, Is.Not.Null);
            Assert.That(rowVersionProperty!.IsConcurrencyToken, Is.True);
            Assert.That(rowVersionProperty.ValueGenerated, Is.EqualTo(ValueGenerated.OnAddOrUpdate));
            Assert.That(rowVersionProperty.GetAfterSaveBehavior(), Is.EqualTo(PropertySaveBehavior.Ignore));
        }

        [Test]
        public void Update_OverridesOriginalRowVersionForOptimisticConcurrency() {
            using PtpDbContext dbContext = CreateDbContext();
            JourneyRepository repository = new JourneyRepository(dbContext);
            Journey journey = CreateTrackedJourney(dbContext, s_rowVersionV2);

            repository.Update(journey, s_rowVersionV1);

            PropertyEntry<Journey, byte[]> property = dbContext.Entry(journey).Property(entity => entity.RowVersion);
            Assert.That(property.OriginalValue, Is.EqualTo(s_rowVersionV1));
            Assert.That(property.CurrentValue, Is.EqualTo(s_rowVersionV2));
        }

        [Test]
        public void Remove_OverridesOriginalRowVersionAndMarksEntityDeleted() {
            using PtpDbContext dbContext = CreateDbContext();
            JourneyRepository repository = new JourneyRepository(dbContext);
            Journey journey = CreateTrackedJourney(dbContext, s_rowVersionV2);

            repository.Remove(journey, s_rowVersionV1);

            EntityEntry<Journey> entry = dbContext.Entry(journey);
            Assert.That(entry.State, Is.EqualTo(EntityState.Deleted));
            Assert.That(entry.Property(entity => entity.RowVersion).OriginalValue, Is.EqualTo(s_rowVersionV1));
        }

        [Test]
        public void RemoveRange_OverridesOriginalRowVersionsAndMarksAllEntitiesDeleted() {
            using PtpDbContext dbContext = CreateDbContext();
            JourneyRepository repository = new JourneyRepository(dbContext);
            Journey journey1 = CreateTrackedJourney(dbContext, s_rowVersionV2, 1);
            Journey journey2 = CreateTrackedJourney(dbContext, s_rowVersionV2, 2);

            Dictionary<long, byte[]> expectedVersions = new Dictionary<long, byte[]> {
                [1] = s_rowVersionV1,
                [2] = s_rowVersionV2
            };

            repository.RemoveRange(new Journey[] { journey1, journey2 }, expectedVersions);

            EntityEntry<Journey> entry1 = dbContext.Entry(journey1);
            EntityEntry<Journey> entry2 = dbContext.Entry(journey2);
            Assert.That(entry1.State, Is.EqualTo(EntityState.Deleted));
            Assert.That(entry1.Property(entity => entity.RowVersion).OriginalValue, Is.EqualTo(s_rowVersionV1));
            Assert.That(entry2.State, Is.EqualTo(EntityState.Deleted));
            Assert.That(entry2.Property(entity => entity.RowVersion).OriginalValue, Is.EqualTo(s_rowVersionV2));
        }

        [Test]
        public void ApplyAuditTimestamps_WhenJourneyPlaceAddedOrRemoved_MarksParentJourneyUpdatedAtModified() {
            using PtpDbContext dbContext = CreateDbContext();
            Journey journey = CreateTrackedJourney(dbContext, s_rowVersionV1);
            DateTime originalUpdatedAt = journey.UpdatedAt;

            journey.JourneyPlaces.Add(new JourneyPlace {
                Journey = journey,
                PlaceId = 10
            });

            dbContext.ApplyAuditTimestamps();

            EntityEntry<Journey> entry = dbContext.Entry(journey);
            Assert.That(entry.State, Is.EqualTo(EntityState.Modified));
            Assert.That(entry.Property(entity => entity.UpdatedAt).IsModified, Is.True);
            Assert.That(entry.Property(entity => entity.CreatedAt).IsModified, Is.False);
            Assert.That(entry.Property(entity => entity.Name).IsModified, Is.False);
            Assert.That(journey.UpdatedAt, Is.GreaterThan(originalUpdatedAt));
        }

        [Test]
        public void ApplyAuditTimestamps_WhenNoJourneyOrPlaceChanges_KeepsJourneyUnchanged() {
            using PtpDbContext dbContext = CreateDbContext();
            Journey journey = CreateTrackedJourney(dbContext, s_rowVersionV1);

            dbContext.ApplyAuditTimestamps();

            EntityEntry<Journey> entry = dbContext.Entry(journey);
            Assert.That(entry.State, Is.EqualTo(EntityState.Unchanged));
        }

        private static PtpDbContext CreateDbContext() {
            DbContextOptions<PtpDbContext> options = new DbContextOptionsBuilder<PtpDbContext>()
                .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=PtpConcurrencyUnitTest;")
                .Options;

            return new PtpDbContext(options);
        }

        private static Journey CreateTrackedJourney(PtpDbContext dbContext, byte[] rowVersion, long id = 1) {
            Journey journey = new Journey {
                Id = id,
                Name = "Trip to Tokyo",
                Description = "Spring visit",
                CountryId = 1,
                StartDate = new DateOnly(2026, 4, 1),
                Status = JourneyStatus.Planning,
                RowVersion = rowVersion,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            dbContext.Attach(journey);
            return journey;
        }

        #endregion Methods
    }
}
