using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ptp.Business.Dtos.Journeys;
using Ptp.Business.Interfaces;
using Ptp.Common.Constants;
using Ptp.Common.Enums;
using Ptp.Common.Exceptions;
using Ptp.Common.Helpers;
using Ptp.Common.Interfaces;
using Ptp.Data.Interfaces;

namespace Ptp.Business.Validators {
    public sealed class JourneyValidator : IJourneyValidator {
        #region Fields

        private readonly IReferenceDataRepository m_referenceDataRepository;
        private readonly IMessageLocalizer m_localizer;

        #endregion Fields

        #region Constructors

        public JourneyValidator(IReferenceDataRepository referenceDataRepository, IMessageLocalizer localizer) {
            m_referenceDataRepository = referenceDataRepository;
            m_localizer = localizer;
        }

        #endregion Constructors

        #region Methods

        public async Task ValidateCreateAsync(
            CreateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            List<FieldError> fieldErrors = new List<FieldError>();
            await ValidateUpsertFieldsAsync(request, culture, fieldErrors, cancellationToken);
            ThrowIfAnyErrors(fieldErrors, LocalizationKeys.VALIDATION_REQUIRED_TOP, culture);
        }

        public async Task ValidateUpdateAsync(
            long journeyId,
            UpdateJourneyRequestDto request,
            CultureInfo culture,
            CancellationToken cancellationToken = default) {
            List<FieldError> fieldErrors = new List<FieldError>();

            if (journeyId <= 0) {
                string idMessage = m_localizer.GetText(LocalizationKeys.VALIDATION_ID_INVALID, culture);
                fieldErrors.Add(new FieldError("id", idMessage));
            }

            bool isValidRowVersion = RowVersionHelper.TryDecode(request.RowVersion, out byte[] _);
            if (!isValidRowVersion) {
                string versionMessage = m_localizer.GetText(LocalizationKeys.VALIDATION_VERSION_INVALID, culture);
                fieldErrors.Add(new FieldError("rowVersion", versionMessage));
            }

            await ValidateUpsertFieldsAsync(request, culture, fieldErrors, cancellationToken);
            ThrowIfAnyErrors(fieldErrors, LocalizationKeys.VALIDATION_REQUIRED_TOP, culture);
        }

        public void ValidateSearch(JourneySearchRequestDto request, CultureInfo culture) {
            List<FieldError> fieldErrors = new List<FieldError>();

            bool isKeywordTooLong = !string.IsNullOrEmpty(request.Keyword)
                && request.Keyword.Trim().Length > ValidationConstants.MAX_NAME_LENGTH;
            if (isKeywordTooLong) {
                AddMaxLengthError(
                    "keyword",
                    LocalizationKeys.FIELD_NAME,
                    ValidationConstants.MAX_NAME_LENGTH,
                    culture,
                    fieldErrors);
            }

            bool isAmountFromNegative = request.AmountFrom.HasValue
                && request.AmountFrom.Value < ValidationConstants.MIN_AMOUNT_VALUE;
            if (isAmountFromNegative) {
                string message = m_localizer.GetText(LocalizationKeys.VALIDATION_AMOUNT_INVALID, culture);
                fieldErrors.Add(new FieldError("amountFrom", message));
            }

            bool isAmountToNegative = request.AmountTo.HasValue
                && request.AmountTo.Value < ValidationConstants.MIN_AMOUNT_VALUE;
            if (isAmountToNegative) {
                string message = m_localizer.GetText(LocalizationKeys.VALIDATION_AMOUNT_INVALID, culture);
                fieldErrors.Add(new FieldError("amountTo", message));
            }

            bool isAmountRangeInvalid = request.AmountFrom.HasValue
                && request.AmountTo.HasValue
                && request.AmountFrom.Value > request.AmountTo.Value;
            if (isAmountRangeInvalid) {
                string amountLabel = m_localizer.GetText(LocalizationKeys.FIELD_AMOUNT, culture);
                string message = m_localizer.GetText(LocalizationKeys.VALIDATION_RANGE_INVALID, culture, amountLabel);
                fieldErrors.Add(new FieldError("amount", message));
            }

            bool isStartDateRangeInvalid = request.StartDateFrom.HasValue
                && request.StartDateTo.HasValue
                && request.StartDateFrom.Value > request.StartDateTo.Value;
            if (isStartDateRangeInvalid) {
                string startLabel = m_localizer.GetText(LocalizationKeys.FIELD_START_DATE, culture);
                string message = m_localizer.GetText(LocalizationKeys.VALIDATION_RANGE_INVALID, culture, startLabel);
                fieldErrors.Add(new FieldError("startDate", message));
            }

            bool isEndDateRangeInvalid = request.EndDateFrom.HasValue
                && request.EndDateTo.HasValue
                && request.EndDateFrom.Value > request.EndDateTo.Value;
            if (isEndDateRangeInvalid) {
                string endLabel = m_localizer.GetText(LocalizationKeys.FIELD_END_DATE, culture);
                string message = m_localizer.GetText(LocalizationKeys.VALIDATION_RANGE_INVALID, culture, endLabel);
                fieldErrors.Add(new FieldError("endDate", message));
            }

            bool hasErrors = fieldErrors.Count > 0;
            if (hasErrors) {
                throw new BusinessValidationException(
                    LocalizationKeys.VALIDATION_RANGE_INVALID,
                    fieldErrors[0].Message,
                    fieldErrors);
            }
        }

        public void ValidateIdAndRowVersion(long journeyId, string? rowVersion, CultureInfo culture) {
            List<FieldError> fieldErrors = new List<FieldError>();

            if (journeyId <= 0) {
                string idMessage = m_localizer.GetText(LocalizationKeys.VALIDATION_ID_INVALID, culture);
                fieldErrors.Add(new FieldError("id", idMessage));
            }

            bool isValidRowVersion = RowVersionHelper.TryDecode(rowVersion, out byte[] _);
            if (!isValidRowVersion) {
                string versionMessage = m_localizer.GetText(LocalizationKeys.VALIDATION_VERSION_INVALID, culture);
                fieldErrors.Add(new FieldError("rowVersion", versionMessage));
            }

            bool hasErrors = fieldErrors.Count > 0;
            if (hasErrors) {
                throw new BusinessValidationException(
                    LocalizationKeys.VALIDATION_VERSION_INVALID,
                    fieldErrors[0].Message,
                    fieldErrors);
            }
        }

        public void ValidateBulkDelete(BulkDeleteJourneysRequestDto request, CultureInfo culture) {
            List<DeleteJourneyItemDto> items = request.Items ?? new List<DeleteJourneyItemDto>();
            if (items.Count == 0) {
                string emptyMessage = m_localizer.GetText(LocalizationKeys.ERROR_BULK_DELETE_EMPTY, culture);
                throw new BusinessValidationException(
                    LocalizationKeys.ERROR_BULK_DELETE_EMPTY,
                    emptyMessage,
                    Array.Empty<FieldError>());
            }

            List<FieldError> fieldErrors = new List<FieldError>();
            HashSet<long> seenIds = new HashSet<long>();
            int itemIndex = 0;
            foreach (DeleteJourneyItemDto item in items) {
                if (item.Id <= 0) {
                    string idMessage = m_localizer.GetText(LocalizationKeys.VALIDATION_ID_INVALID, culture);
                    fieldErrors.Add(new FieldError($"items[{itemIndex}].id", idMessage));
                } else {
                    bool isUniqueId = seenIds.Add(item.Id);
                    if (!isUniqueId) {
                        string duplicateMessage = m_localizer.GetText(
                            LocalizationKeys.VALIDATION_DUPLICATE_ID,
                            culture);
                        fieldErrors.Add(new FieldError($"items[{itemIndex}].id", duplicateMessage));
                    }
                }

                bool isValidRowVersion = RowVersionHelper.TryDecode(item.RowVersion, out byte[] _);
                if (!isValidRowVersion) {
                    string versionMessage = m_localizer.GetText(LocalizationKeys.VALIDATION_VERSION_INVALID, culture);
                    fieldErrors.Add(new FieldError($"items[{itemIndex}].rowVersion", versionMessage));
                }

                itemIndex++;
            }

            bool hasErrors = fieldErrors.Count > 0;
            if (hasErrors) {
                throw new BusinessValidationException(
                    LocalizationKeys.VALIDATION_VERSION_INVALID,
                    fieldErrors[0].Message,
                    fieldErrors);
            }
        }

        private async Task ValidateUpsertFieldsAsync(
            CreateJourneyRequestDto request,
            CultureInfo culture,
            List<FieldError> fieldErrors,
            CancellationToken cancellationToken) {
            ValidateRequiredAndLengths(request, culture, fieldErrors);
            ValidateDatesAndDuration(request, culture, fieldErrors);
            ValidateAmount(request, culture, fieldErrors);
            await ValidateReferenceIdsAsync(request, culture, fieldErrors, cancellationToken);
        }

        private void ValidateRequiredAndLengths(
            CreateJourneyRequestDto request,
            CultureInfo culture,
            List<FieldError> fieldErrors) {
            string rawName = request.Name ?? string.Empty;
            string trimmedName = rawName.Trim();
            bool isNameMissing = string.IsNullOrEmpty(trimmedName);
            if (isNameMissing) {
                AddRequiredError("name", LocalizationKeys.FIELD_NAME, culture, fieldErrors);
            } else if (rawName.Contains('\0')) {
                AddInvalidCharacterError("name", LocalizationKeys.FIELD_NAME, culture, fieldErrors);
            } else if (trimmedName.Length > ValidationConstants.MAX_NAME_LENGTH) {
                AddMaxLengthError(
                    "name",
                    LocalizationKeys.FIELD_NAME,
                    ValidationConstants.MAX_NAME_LENGTH,
                    culture,
                    fieldErrors);
            }

            string rawDescription = request.Description ?? string.Empty;
            string trimmedDescription = rawDescription.Trim();
            bool isDescriptionMissing = string.IsNullOrEmpty(trimmedDescription);
            if (isDescriptionMissing) {
                AddRequiredError("description", LocalizationKeys.FIELD_DESCRIPTION, culture, fieldErrors);
            } else if (rawDescription.Contains('\0')) {
                AddInvalidCharacterError("description", LocalizationKeys.FIELD_DESCRIPTION, culture, fieldErrors);
            } else if (trimmedDescription.Length > ValidationConstants.MAX_DESCRIPTION_LENGTH) {
                AddMaxLengthError(
                    "description",
                    LocalizationKeys.FIELD_DESCRIPTION,
                    ValidationConstants.MAX_DESCRIPTION_LENGTH,
                    culture,
                    fieldErrors);
            }

            bool isCountryMissing = !request.CountryId.HasValue || request.CountryId.Value <= 0;
            if (isCountryMissing) {
                AddRequiredError("countryId", LocalizationKeys.FIELD_COUNTRY, culture, fieldErrors);
            }

            bool isStartDateMissing = !request.StartDate.HasValue;
            if (isStartDateMissing) {
                AddRequiredError("startDate", LocalizationKeys.FIELD_START_DATE, culture, fieldErrors);
            }

            bool isStatusValid = request.Status.HasValue && Enum.IsDefined(typeof(JourneyStatus), request.Status.Value);
            if (!isStatusValid) {
                AddRequiredError("status", LocalizationKeys.FIELD_STATUS, culture, fieldErrors);
            }
        }

        private void ValidateDatesAndDuration(
            CreateJourneyRequestDto request,
            CultureInfo culture,
            List<FieldError> fieldErrors) {
            bool hasBothDates = request.StartDate.HasValue && request.EndDate.HasValue;
            bool isDateRangeValid = false;

            if (hasBothDates) {
                bool isEndBeforeOrEqualStart = request.EndDate!.Value <= request.StartDate!.Value;
                if (isEndBeforeOrEqualStart) {
                    string message = m_localizer.GetText(LocalizationKeys.VALIDATION_END_DATE_GREATER, culture);
                    fieldErrors.Add(new FieldError("endDate", message));
                } else {
                    isDateRangeValid = true;
                }
            }

            bool hasInvalidDay = request.DurationDay.HasValue
                && request.DurationDay.Value < ValidationConstants.MIN_DURATION_VALUE;
            if (hasInvalidDay) {
                string message = m_localizer.GetText(LocalizationKeys.VALIDATION_DURATION_POSITIVE, culture);
                fieldErrors.Add(new FieldError("durationDay", message));
            }

            bool hasInvalidNight = request.DurationNight.HasValue
                && request.DurationNight.Value < ValidationConstants.MIN_DURATION_VALUE;
            if (hasInvalidNight) {
                string message = m_localizer.GetText(LocalizationKeys.VALIDATION_DURATION_POSITIVE, culture);
                fieldErrors.Add(new FieldError("durationNight", message));
            }

            bool hasBothDurations = request.DurationDay.HasValue
                && request.DurationNight.HasValue
                && !hasInvalidDay
                && !hasInvalidNight;
            if (hasBothDurations) {
                int difference = Math.Abs(request.DurationDay!.Value - request.DurationNight!.Value);
                if (difference > ValidationConstants.MAX_DURATION_DIFFERENCE) {
                    string message = m_localizer.GetText(LocalizationKeys.VALIDATION_DURATION_INVALID, culture);
                    fieldErrors.Add(new FieldError("duration", message));
                }
            }

            if (isDateRangeValid) {
                int maxDuration = request.EndDate!.Value.DayNumber - request.StartDate!.Value.DayNumber + 1;
                if (request.DurationDay.HasValue && request.DurationDay.Value > maxDuration) {
                    string message = m_localizer.GetText(LocalizationKeys.VALIDATION_DURATION_DAY_MISMATCH, culture);
                    fieldErrors.Add(new FieldError("durationDay", message));
                }

                if (request.DurationNight.HasValue && request.DurationNight.Value > maxDuration) {
                    string message = m_localizer.GetText(LocalizationKeys.VALIDATION_DURATION_NIGHT_MISMATCH, culture);
                    fieldErrors.Add(new FieldError("durationNight", message));
                }
            }
        }

        private void ValidateAmount(
            CreateJourneyRequestDto request,
            CultureInfo culture,
            List<FieldError> fieldErrors) {
            if (!request.Amount.HasValue) {
                return;
            }

            decimal amountValue = request.Amount.Value;
            bool isOutOfRange = amountValue < ValidationConstants.MIN_AMOUNT_VALUE
                || amountValue > ValidationConstants.MAX_AMOUNT_VALUE;
            bool hasExcessivePrecision = decimal.Round(amountValue, ValidationConstants.AMOUNT_SCALE) != amountValue;

            if (isOutOfRange || hasExcessivePrecision) {
                string message = m_localizer.GetText(LocalizationKeys.VALIDATION_AMOUNT_INVALID, culture);
                fieldErrors.Add(new FieldError("amount", message));
            }
        }

        private async Task ValidateReferenceIdsAsync(
            CreateJourneyRequestDto request,
            CultureInfo culture,
            List<FieldError> fieldErrors,
            CancellationToken cancellationToken) {
            bool hasValidCountryId = request.CountryId.HasValue && request.CountryId.Value > 0;
            if (hasValidCountryId) {
                long countryId = request.CountryId!.Value;
                bool countryExists = await m_referenceDataRepository.CountryExistsAsync(countryId, cancellationToken);
                if (!countryExists) {
                    string message = m_localizer.GetText(LocalizationKeys.VALIDATION_COUNTRY_INVALID, culture);
                    fieldErrors.Add(new FieldError("countryId", message));
                } else {
                    List<long> distinctPlaceIds = (request.PlaceIds ?? new List<long>()).Distinct().ToList();
                    bool hasPlaces = distinctPlaceIds.Count > 0;
                    if (hasPlaces) {
                        int validPlaceCount = await m_referenceDataRepository.CountValidPlacesForCountryAsync(
                            countryId,
                            distinctPlaceIds,
                            cancellationToken);

                        if (validPlaceCount != distinctPlaceIds.Count) {
                            string message = m_localizer.GetText(LocalizationKeys.VALIDATION_PLACE_INVALID, culture);
                            fieldErrors.Add(new FieldError("placeIds", message));
                        }
                    }
                }
            }

            if (request.CurrencyId.HasValue) {
                bool currencyExists = await m_referenceDataRepository.CurrencyExistsAsync(
                    request.CurrencyId.Value,
                    cancellationToken);

                if (!currencyExists) {
                    string message = m_localizer.GetText(LocalizationKeys.VALIDATION_CURRENCY_INVALID, culture);
                    fieldErrors.Add(new FieldError("currencyId", message));
                }
            }
        }

        private void ThrowIfAnyErrors(List<FieldError> fieldErrors, string topMessageKey, CultureInfo culture) {
            bool hasErrors = fieldErrors.Count > 0;
            if (hasErrors) {
                string topMessage = m_localizer.GetText(topMessageKey, culture);
                throw new BusinessValidationException(topMessageKey, topMessage, fieldErrors);
            }
        }

        private void AddRequiredError(
            string fieldName,
            string fieldLabelKey,
            CultureInfo culture,
            List<FieldError> fieldErrors) {
            string fieldLabel = m_localizer.GetText(fieldLabelKey, culture);
            string message = m_localizer.GetText(LocalizationKeys.VALIDATION_FIELD_REQUIRED, culture, fieldLabel);
            fieldErrors.Add(new FieldError(fieldName, message));
        }

        private void AddMaxLengthError(
            string fieldName,
            string fieldLabelKey,
            int maxLength,
            CultureInfo culture,
            List<FieldError> fieldErrors) {
            string fieldLabel = m_localizer.GetText(fieldLabelKey, culture);
            string message = m_localizer.GetText(
                LocalizationKeys.VALIDATION_MAX_LENGTH,
                culture,
                fieldLabel,
                maxLength);
            fieldErrors.Add(new FieldError(fieldName, message));
        }

        private void AddInvalidCharacterError(
            string fieldName,
            string fieldLabelKey,
            CultureInfo culture,
            List<FieldError> fieldErrors) {
            string fieldLabel = m_localizer.GetText(fieldLabelKey, culture);
            string message = m_localizer.GetText(LocalizationKeys.VALIDATION_INVALID_CHARACTERS, culture, fieldLabel);
            fieldErrors.Add(new FieldError(fieldName, message));
        }

        #endregion Methods
    }
}
