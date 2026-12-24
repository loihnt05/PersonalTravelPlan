using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ptp.Api.Extensions;
using Ptp.Api.Middleware;
using Ptp.Data.Context;
using Ptp.Data.Seed;

namespace Ptp.Api {
    public sealed class Program {
        #region Methods

        public static async Task Main(string[] args) {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
            builder.Services.AddPtpServices(builder.Configuration);

            WebApplication app = builder.Build();

            app.UseMiddleware<GlobalExceptionMiddleware>();
            app.UseMiddleware<SecurityHeadersMiddleware>();
            app.UseRequestLocalization();
            app.UseCors(Ptp.Api.Extensions.ServiceCollectionExtensions.CORS_POLICY_NAME);

            bool isDevelopment = app.Environment.IsDevelopment();
            if (isDevelopment) {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.MapControllers();

            await InitializeDatabaseAsync(app);
            await app.RunAsync();
        }

        private static async Task InitializeDatabaseAsync(WebApplication app) {
            using (IServiceScope scope = app.Services.CreateScope()) {
                PtpDbContext dbContext = scope.ServiceProvider.GetRequiredService<PtpDbContext>();
                ILogger<Program> logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

                try {
                    await dbContext.Database.MigrateAsync();
                    await ReferenceDataSeeder.SeedAsync(dbContext);
                } catch (Exception exception) {
                    logger.LogError(exception, "Failed to initialize or seed database on startup.");
                    throw;
                }
            }
        }

        #endregion Methods
    }
}
