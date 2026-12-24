using Microsoft.EntityFrameworkCore;
using Ptp.Data.Entities;

namespace Ptp.Data.Context {
    public sealed class PtpDbContext : DbContext {
        #region Constructors

        public PtpDbContext(DbContextOptions<PtpDbContext> options)
            : base(options) {
        }

        #endregion Constructors

        #region Properties

        public DbSet<Country> Countries {
            get {
                return Set<Country>();
            }
        }

        public DbSet<Place> Places {
            get {
                return Set<Place>();
            }
        }

        public DbSet<Currency> Currencies {
            get {
                return Set<Currency>();
            }
        }

        public DbSet<Journey> Journeys {
            get {
                return Set<Journey>();
            }
        }

        public DbSet<JourneyPlace> JourneyPlaces {
            get {
                return Set<JourneyPlace>();
            }
        }

        #endregion Properties

        #region Methods

        protected override void OnModelCreating(ModelBuilder modelBuilder) {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(PtpDbContext).Assembly);
        }

        #endregion Methods
    }
}
