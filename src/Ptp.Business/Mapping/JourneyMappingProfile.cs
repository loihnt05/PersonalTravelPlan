using System;
using System.Collections.Generic;
using System.Linq;
using AutoMapper;
using Ptp.Business.Dtos.Journeys;
using Ptp.Business.Dtos.Reference;
using Ptp.Common.Helpers;
using Ptp.Data.Entities;

namespace Ptp.Business.Mapping {
    public sealed class JourneyMappingProfile : Profile {
        #region Constructors

        public JourneyMappingProfile() {
            ConfigureRequestToEntityMaps();
            ConfigureEntityToResponseMaps();
        }

        #endregion Constructors

        #region Methods

        private void ConfigureRequestToEntityMaps() {
            CreateMap<CreateJourneyRequestDto, Journey>()
                .ForMember(destination => destination.Id, options => options.Ignore())
                .ForMember(destination => destination.RowVersion, options => options.Ignore())
                .ForMember(destination => destination.CreatedAt, options => options.Ignore())
                .ForMember(destination => destination.UpdatedAt, options => options.Ignore())
                .ForMember(destination => destination.Country, options => options.Ignore())
                .ForMember(destination => destination.Currency, options => options.Ignore())
                .ForMember(destination => destination.JourneyPlaces, options => options.Ignore())
                .ForMember(destination => destination.Name, options => options.MapFrom(source => source.Name!.Trim()))
                .ForMember(
                    destination => destination.Description,
                    options => options.MapFrom(source => source.Description!.Trim()))
                .ForMember(
                    destination => destination.CountryId,
                    options => options.MapFrom(source => source.CountryId!.Value))
                .ForMember(
                    destination => destination.StartDate,
                    options => options.MapFrom(source => source.StartDate!.Value))
                .ForMember(
                    destination => destination.Status,
                    options => options.MapFrom(source => source.Status!.Value));

            CreateMap<UpdateJourneyRequestDto, Journey>()
                .IncludeBase<CreateJourneyRequestDto, Journey>();
        }

        private void ConfigureEntityToResponseMaps() {
            CreateMap<Journey, JourneyListItemDto>()
                .ForMember(
                    destination => destination.RowVersion,
                    options => options.MapFrom(source => RowVersionHelper.Encode(source.RowVersion)))
                .ForMember(
                    destination => destination.CountryName,
                    options => options.MapFrom((source, _, _, context) => ResolveCountryName(source, context)))
                .ForMember(
                    destination => destination.CountryFlagCode,
                    options => options.MapFrom(source => ResolveCountryFlagCode(source)))
                .ForMember(
                    destination => destination.CurrencyCode,
                    options => options.MapFrom(source => ResolveCurrencyCode(source)))
                .ForMember(
                    destination => destination.Status,
                    options => options.MapFrom(source => source.Status.ToString()))
                .ForMember(
                    destination => destination.StatusLabel,
                    options => options.MapFrom((source, _, _, context) =>
                        MappingContextHelper.GetStatusLabel(context, source.Status)));

            CreateMap<Journey, JourneyDetailDto>()
                .IncludeBase<Journey, JourneyListItemDto>()
                .ForMember(
                    destination => destination.Places,
                    options => options.MapFrom((source, _, _, context) => ResolvePlaces(source, context)))
                .ForMember(
                    destination => destination.PlaceIds,
                    options => options.MapFrom((source, _, _, context) => ResolvePlaceIds(source, context)));
        }

        private static string ResolveCountryName(Journey journey, ResolutionContext context) {
            if (journey.Country == null) {
                return string.Empty;
            }

            return MappingContextHelper.IsFrench(context)
                ? journey.Country.NameFr
                : journey.Country.NameEn;
        }

        private static string ResolveCountryFlagCode(Journey journey) {
            return journey.Country != null ? journey.Country.FlagCode : string.Empty;
        }

        private static string? ResolveCurrencyCode(Journey journey) {
            return journey.Currency?.Code;
        }

        private static List<PlaceDto> ResolvePlaces(Journey journey, ResolutionContext context) {
            List<Place> places = journey.JourneyPlaces
                .Where(journeyPlace => journeyPlace.Place != null)
                .Select(journeyPlace => journeyPlace.Place)
                .ToList();

            return context.Mapper
                .Map<List<PlaceDto>>(places)
                .OrderBy(place => place.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static List<long> ResolvePlaceIds(Journey journey, ResolutionContext context) {
            return ResolvePlaces(journey, context)
                .Select(place => place.Id)
                .ToList();
        }

        #endregion Methods
    }
}