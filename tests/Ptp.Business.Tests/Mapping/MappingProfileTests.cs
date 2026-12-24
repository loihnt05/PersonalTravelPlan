using AutoMapper;
using NUnit.Framework;
using Ptp.Business.Mapping;

namespace Ptp.Business.Tests.Mapping {
    [TestFixture]
    public sealed class MappingProfileTests {
        #region Methods

        [Test]
        public void AutoMapperProfiles_ConfigurationIsValid() {
            MapperConfiguration configuration = new MapperConfiguration(cfg => {
                cfg.AddProfile<ReferenceDataMappingProfile>();
                cfg.AddProfile<JourneyMappingProfile>();
            });

            configuration.AssertConfigurationIsValid();
        }

        #endregion Methods
    }
}
