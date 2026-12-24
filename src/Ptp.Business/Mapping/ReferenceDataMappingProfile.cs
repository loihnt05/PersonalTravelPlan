using AutoMapper;
using Ptp.Business.Dtos.Reference;
using Ptp.Data.Entities;

namespace Ptp.Business.Mapping {
    public sealed class ReferenceDataMappingProfile : Profile {
        #region Constructors

        public ReferenceDataMappingProfile() {
            CreateMap<Country, CountryDto>()
                .ForMember(
                    destination => destination.Name,
                    options => options.MapFrom((source, _, _, context) =>
                        MappingContextHelper.IsFrench(context) ? source.NameFr : source.NameEn));

            CreateMap<Currency, CurrencyDto>()
                .ForMember(
                    destination => destination.Name,
                    options => options.MapFrom((source, _, _, context) =>
                        MappingContextHelper.IsFrench(context) ? source.NameFr : source.NameEn));

            CreateMap<Place, PlaceDto>()
                .ForMember(
                    destination => destination.Name,
                    options => options.MapFrom((source, _, _, context) =>
                        MappingContextHelper.IsFrench(context) ? source.NameFr : source.NameEn));
        }

        #endregion Constructors
    }
}
