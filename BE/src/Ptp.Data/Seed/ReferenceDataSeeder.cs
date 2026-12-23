using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Ptp.Data.Context;
using Ptp.Data.Entities;

namespace Ptp.Data.Seed {
    public static class ReferenceDataSeeder {
        #region Methods

        public static async Task SeedAsync(PtpDbContext dbContext, CancellationToken cancellationToken = default) {
            await SeedCountriesAndPlacesAsync(dbContext, cancellationToken);
            await SeedCurrenciesAsync(dbContext, cancellationToken);
        }

        private static async Task SeedCountriesAndPlacesAsync(
            PtpDbContext dbContext,
            CancellationToken cancellationToken) {
            bool hasCountries = await dbContext.Countries.AnyAsync(cancellationToken);
            if (hasCountries) {
                return;
            }

            List<Country> countries = new List<Country> {
                CreateCountry("VN", "Vietnam", "Vietnam", "vn", new (string En, string Fr)[] {
                    ("Da Nang", "Da Nang"),
                    ("Hanoi", "Hanoï"),
                    ("Ho Chi Minh City", "Hô-Chi-Minh-Ville"),
                    ("Hoi An", "Hoi An"),
                    ("Phu Quoc", "Phu Quoc")
                }),
                CreateCountry("US", "United States", "États-Unis", "us", new (string En, string Fr)[] {
                    ("California", "Californie"),
                    ("Kentucky", "Kentucky"),
                    ("New York", "New York"),
                    ("Texas", "Texas"),
                    ("Washington DC", "Washington DC")
                }),
                CreateCountry("FR", "France", "France", "fr", new (string En, string Fr)[] {
                    ("Bordeaux", "Bordeaux"),
                    ("Lyon", "Lyon"),
                    ("Marseille", "Marseille"),
                    ("Nice", "Nice"),
                    ("Paris", "Paris")
                }),
                CreateCountry("CH", "Switzerland", "Suisse", "ch", new (string En, string Fr)[] {
                    ("Bern", "Berne"),
                    ("Geneva", "Genève"),
                    ("Lausanne", "Lausanne"),
                    ("Lucerne", "Lucerne"),
                    ("Zurich", "Zurich")
                }),
                CreateCountry("JP", "Japan", "Japon", "jp", new (string En, string Fr)[] {
                    ("Hokkaido", "Hokkaido"),
                    ("Kyoto", "Kyoto"),
                    ("Osaka", "Osaka"),
                    ("Tokyo", "Tokyo")
                }),
                CreateCountry("DE", "Germany", "Allemagne", "de", new (string En, string Fr)[] {
                    ("Berlin", "Berlin"),
                    ("Frankfurt", "Francfort"),
                    ("Hamburg", "Hambourg"),
                    ("Munich", "Munich")
                }),
                CreateCountry("GB", "United Kingdom", "Royaume-Uni", "gb", new (string En, string Fr)[] {
                    ("Edinburgh", "Édimbourg"),
                    ("Liverpool", "Liverpool"),
                    ("London", "Londres"),
                    ("Manchester", "Manchester")
                }),
                CreateCountry("AU", "Australia", "Australie", "au", new (string En, string Fr)[] {
                    ("Brisbane", "Brisbane"),
                    ("Melbourne", "Melbourne"),
                    ("Perth", "Perth"),
                    ("Sydney", "Sydney")
                })
            };

            await dbContext.Countries.AddRangeAsync(countries, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        private static async Task SeedCurrenciesAsync(
            PtpDbContext dbContext,
            CancellationToken cancellationToken) {
            bool hasCurrencies = await dbContext.Currencies.AnyAsync(cancellationToken);
            if (hasCurrencies) {
                return;
            }

            List<Currency> currencies = new List<Currency> {
                new Currency {
                    Code = "AUD",
                    NameEn = "Australian Dollar",
                    NameFr = "Dollar australien",
                    Symbol = "A$"
                },
                new Currency { Code = "CHF", NameEn = "Swiss Franc", NameFr = "Franc suisse", Symbol = "CHF" },
                new Currency { Code = "EUR", NameEn = "Euro", NameFr = "Euro", Symbol = "€" },
                new Currency { Code = "GBP", NameEn = "British Pound", NameFr = "Livre sterling", Symbol = "£" },
                new Currency { Code = "JPY", NameEn = "Japanese Yen", NameFr = "Yen japonais", Symbol = "¥" },
                new Currency { Code = "USD", NameEn = "US Dollar", NameFr = "Dollar américain", Symbol = "$" },
                new Currency { Code = "VND", NameEn = "Vietnamese Dong", NameFr = "Dong vietnamien", Symbol = "₫" }
            };

            await dbContext.Currencies.AddRangeAsync(currencies, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        private static Country CreateCountry(
            string code,
            string nameEn,
            string nameFr,
            string flagCode,
            (string En, string Fr)[] places) {
            Country country = new Country {
                Code = code,
                NameEn = nameEn,
                NameFr = nameFr,
                FlagCode = flagCode
            };

            foreach ((string enName, string frName) in places) {
                country.Places.Add(new Place {
                    NameEn = enName,
                    NameFr = frName
                });
            }

            return country;
        }

        #endregion Methods
    }
}
