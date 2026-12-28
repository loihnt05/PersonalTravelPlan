using System;
using System.Collections.Generic;
using System.Linq;
using AutoMapper;
using NUnit.Framework;
using Ptp.Business.Dtos.Journeys;
using Ptp.Business.Mapping;
using Ptp.Common.Enums;
using Ptp.Data.Entities;

namespace Ptp.Business.Tests.Mapping {
    [TestFixture]
    public sealed class MappingProfileTests {
        #region Methods

        [Test]
        public void AutoMapperProfiles_ConfigurationIsValid() {
            MapperConfiguration configuration = CreateConfiguration();
            configuration.AssertConfigurationIsValid();
        }

        [Test]
        public void MapCreateAndUpdateRequest_AutomaticallySyncsJourneyPlacesWithoutReplacingUnchangedEntries() {
            IMapper mapper = CreateConfiguration().CreateMapper();

            CreateJourneyRequestDto createRequest = new CreateJourneyRequestDto {
                Name = "Trip",
                Description = "Desc",
                CountryId = 1,
                StartDate = new DateOnly(2026, 6, 1),
                Status = JourneyStatus.Planning,
                PlaceIds = new List<long> { 10, 20, 20 }
            };

            Journey journey = mapper.Map<Journey>(createRequest);
            Assert.That(
                journey.JourneyPlaces.Select(jp => jp.PlaceId).OrderBy(id => id),
                Is.EqualTo(new long[] { 10, 20 }));

            JourneyPlace retainedPlace = journey.JourneyPlaces.Single(jp => jp.PlaceId == 20);

            UpdateJourneyRequestDto updateRequest = new UpdateJourneyRequestDto {
                Name = "Updated Trip",
                Description = "Updated Desc",
                CountryId = 1,
                StartDate = new DateOnly(2026, 6, 1),
                Status = JourneyStatus.Planning,
                RowVersion = new byte[] { 0, 0, 0, 0, 0, 0, 0, 1 },
                PlaceIds = new List<long> { 20, 30, 30 }
            };

            mapper.Map(updateRequest, journey);

            Assert.That(
                journey.JourneyPlaces.Select(jp => jp.PlaceId).OrderBy(id => id),
                Is.EqualTo(new long[] { 20, 30 }));
            Assert.That(journey.JourneyPlaces.Single(jp => jp.PlaceId == 20), Is.SameAs(retainedPlace));
        }

        private static MapperConfiguration CreateConfiguration() {
            return new MapperConfiguration(cfg => {
                cfg.AddProfile<ReferenceDataMappingProfile>();
                cfg.AddProfile<JourneyMappingProfile>();
            });
        }

        #endregion Methods
    }
}
