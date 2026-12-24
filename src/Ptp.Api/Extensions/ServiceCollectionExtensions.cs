using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ptp.Api.Helpers;
using Ptp.Api.Models;
using Ptp.Business.Interfaces;
using Ptp.Business.Mapping;
using Ptp.Business.Options;
using Ptp.Business.Services;
using Ptp.Business.Storage;
using Ptp.Business.Validators;
using Ptp.Common.Constants;
using Ptp.Common.Exceptions;
using Ptp.Common.Interfaces;
using Ptp.Common.Localization;
using Ptp.Data.Context;
using Ptp.Data.Interfaces;
using Ptp.Data.Repositories;

namespace Ptp.Api.Extensions {
    public static class ServiceCollectionExtensions {
        #region Fields

        public const string CORS_POLICY_NAME = "PtpCorsPolicy";

        #endregion Fields

        #region Methods

        public static IServiceCollection AddPtpServices(
            this IServiceCollection services,
            IConfiguration configuration) {
            string connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Database connection string 'DefaultConnection' is missing.");

            services.AddDbContext<PtpDbContext>(options => {
                options.UseSqlServer(connectionString);
            });

            services.Configure<SearchOptions>(configuration.GetSection(SearchOptions.SECTION_NAME));
            services.Configure<FileUploadOptions>(configuration.GetSection(FileUploadOptions.SECTION_NAME));

            services.AddAutoMapper(typeof(JourneyMappingProfile).Assembly);

            services.AddSingleton<IMessageLocalizer, ResourceMessageLocalizer>();
            services.AddSingleton<IFileStorageService, LocalFileStorageService>();
            services.AddSingleton<IMultipartFormReader, MultipartFormReader>();

            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IReferenceDataRepository, ReferenceDataRepository>();
            services.AddScoped<IJourneyRepository, JourneyRepository>();

            services.AddScoped<IJourneyValidator, JourneyValidator>();
            services.AddScoped<IImageFileValidator, ImageFileValidator>();

            services.AddScoped<IReferenceDataService, ReferenceDataService>();
            services.AddScoped<IJourneyService, JourneyService>();

            ConfigureLocalization(services);
            ConfigureCors(services, configuration);

            services.AddControllers()
                .ConfigureApiBehaviorOptions(options => {
                    options.InvalidModelStateResponseFactory = context => {
                        IMessageLocalizer localizer = context.HttpContext.RequestServices
                            .GetRequiredService<IMessageLocalizer>();
                        List<FieldError> fieldErrors = context.ModelState
                            .Where(entry => entry.Value != null && entry.Value.Errors.Count > 0)
                            .SelectMany(entry => entry.Value!.Errors.Select(error => new FieldError(
                                entry.Key,
                                string.IsNullOrWhiteSpace(error.ErrorMessage)
                                    ? localizer.GetText(LocalizationKeys.VALIDATION_DURATION_INVALID)
                                    : error.ErrorMessage)))
                            .ToList();

                        ApiResponse<object> errorResponse = ApiResponse<object>.Fail(
                            Microsoft.AspNetCore.Http.StatusCodes.Status400BadRequest,
                            ErrorCodes.VALIDATION_FAILED,
                            localizer.GetText(LocalizationKeys.VALIDATION_REQUIRED_TOP),
                            fieldErrors,
                            context.HttpContext.TraceIdentifier);

                        return new BadRequestObjectResult(errorResponse);
                    };
                })
                .AddJsonOptions(options => {
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                });

            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen();

            return services;
        }

        private static void ConfigureLocalization(IServiceCollection services) {
            CultureInfo[] supportedCultures = new CultureInfo[] {
                new CultureInfo(ValidationConstants.ENGLISH_LANGUAGE),
                new CultureInfo(ValidationConstants.FRENCH_LANGUAGE)
            };

            services.Configure<RequestLocalizationOptions>(options => {
                options.DefaultRequestCulture = new RequestCulture(ValidationConstants.ENGLISH_LANGUAGE);
                options.SupportedCultures = supportedCultures;
                options.SupportedUICultures = supportedCultures;
                options.RequestCultureProviders = new List<IRequestCultureProvider> {
                    new AcceptLanguageHeaderRequestCultureProvider()
                };
            });
        }

        private static void ConfigureCors(IServiceCollection services, IConfiguration configuration) {
            string[] allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                ?? Array.Empty<string>();

            services.AddCors(options => {
                options.AddPolicy(CORS_POLICY_NAME, policyBuilder => {
                    policyBuilder.WithOrigins(allowedOrigins)
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                });
            });
        }

        #endregion Methods
    }
}
