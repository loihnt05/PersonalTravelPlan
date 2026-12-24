using System;
using System.Collections.Generic;
using System.Linq;
using AutoMapper;
using Ptp.Business.Dtos.Images;
using Ptp.Business.Dtos.Journeys;
using Ptp.Business.Dtos.Reference;
using Ptp.Common.Helpers;
using Ptp.Data.Entities;

namespace Ptp.Business.Mapping {
    public sealed class JourneyMappingProfile : Profile {
        #region Fields

        private const string IMAGE_URL_PREFIX = "/api/journeys/images/";

        #endregion Fields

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
                .ForMember(destination => destination.Images, options => options.Ignore())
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
                .ForMember(destination => destination.Id, options => options.Ignore())
                .ForMember(destination => destination.RowVersion, options => options.Ignore())
                .ForMember(destination => destination.CreatedAt, options => options.Ignore())
                .ForMember(destination => destination.UpdatedAt, options => options.Ignore())
                .ForMember(destination => destination.Country, options => options.Ignore())
                .ForMember(destination => destination.Currency, options => options.Ignore())
                .ForMember(destination => destination.JourneyPlaces, options => options.Ignore())
                .ForMember(destination => destination.Images, options => options.Ignore())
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
        }

        private void ConfigureEntityToResponseMaps() {
            CreateMap<JourneyImage, JourneyImageDto>()
                .ForMember(
                    destination => destination.Url,
                    options => options.MapFrom(source => BuildImageUrl(source.Id)));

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
                        MappingContextHelper.GetStatusLabel(context, source.Status)))
                .ForMember(
                    destination => destination.ThumbnailImageId,
                    options => options.MapFrom(source => ResolveThumbnailImageId(source)))
                .ForMember(
                    destination => destination.ThumbnailUrl,
                    options => options.MapFrom(source => ResolveThumbnailUrl(source)));

            CreateMap<Journey, JourneyDetailDto>()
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
                    destination => destination.Places,
                    options => options.MapFrom((source, _, _, context) => ResolvePlaces(source, context)))
                .ForMember(
                    destination => destination.PlaceIds,
                    options => options.MapFrom((source, _, _, context) => ResolvePlaceIds(source, context)))
                .ForMember(
                    destination => destination.Images,
                    options => options.MapFrom((source, _, _, context) => ResolveImages(source, context)))
                .ForMember(
                    destination => destination.Status,
                    options => options.MapFrom(source => source.Status.ToString()))
                .ForMember(
                    destination => destination.StatusLabel,
                    options => options.MapFrom((source, _, _, context) =>
                        MappingContextHelper.GetStatusLabel(context, source.Status)));
        }

        private static bool HasMatchingCountry(Journey journey) {
            return journey.Country != null && journey.Country.Id == journey.CountryId;
        }

        private static bool HasMatchingCurrency(Journey journey) {
            return journey.Currency != null
                && journey.CurrencyId.HasValue
                && journey.Currency.Id == journey.CurrencyId.Value;
        }

        private static string ResolveCountryName(Journey journey, ResolutionContext context) {
            if (!HasMatchingCountry(journey)) {
                return string.Empty;
            }

            return MappingContextHelper.IsFrench(context)
                ? journey.Country.NameFr
                : journey.Country.NameEn;
        }

        private static string ResolveCountryFlagCode(Journey journey) {
            return HasMatchingCountry(journey) ? journey.Country.FlagCode : string.Empty;
        }

        private static string? ResolveCurrencyCode(Journey journey) {
            return HasMatchingCurrency(journey) ? journey.Currency!.Code : null;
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
            List<PlaceDto> loadedPlaces = ResolvePlaces(journey, context);
            bool allPlacesLoaded = loadedPlaces.Count > 0 && loadedPlaces.Count == journey.JourneyPlaces.Count;
            if (allPlacesLoaded) {
                return loadedPlaces.Select(place => place.Id).ToList();
            }

            return journey.JourneyPlaces
                .Select(journeyPlace => journeyPlace.PlaceId)
                .Distinct()
                .OrderBy(placeId => placeId)
                .ToList();
        }

        private static string BuildImageUrl(long imageId) {
            return IMAGE_URL_PREFIX + imageId;
        }

        private static long? ResolveThumbnailImageId(Journey journey) {
            if (journey.Images == null || journey.Images.Count == 0) {
                return null;
            }

            return journey.Images
                .OrderBy(image => image.DisplayOrder)
                .ThenBy(image => image.Id)
                .Select(image => (long?)image.Id)
                .FirstOrDefault();
        }

        private static string? ResolveThumbnailUrl(Journey journey) {
            long? thumbnailId = ResolveThumbnailImageId(journey);
            return thumbnailId.HasValue ? BuildImageUrl(thumbnailId.Value) : null;
        }

        private static List<JourneyImageDto> ResolveImages(Journey journey, ResolutionContext context) {
            if (journey.Images == null || journey.Images.Count == 0) {
                return new List<JourneyImageDto>();
            }

            List<JourneyImage> orderedImages = journey.Images
                .OrderBy(image => image.DisplayOrder)
                .ThenBy(image => image.Id)
                .ToList();

            return context.Mapper.Map<List<JourneyImageDto>>(orderedImages);
        }

        #endregion Methods
    }
}