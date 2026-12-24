using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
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

        public DbSet<JourneyImage> JourneyImages {
            get {
                return Set<JourneyImage>();
            }
        }

        #endregion Properties

        #region Methods

        public override int SaveChanges(bool acceptAllChangesOnSuccess) {
            ApplyAuditTimestamps();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default) {
            ApplyAuditTimestamps();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder) {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(PtpDbContext).Assembly);
        }

        private void ApplyAuditTimestamps() {
            DateTime utcNow = DateTime.UtcNow;

            foreach (EntityEntry<BaseEntity> entry in ChangeTracker.Entries<BaseEntity>()) {
                if (entry.State == EntityState.Added) {
                    if (entry.Entity.CreatedAt == default) {
                        entry.Entity.CreatedAt = utcNow;
                    }

                    entry.Entity.UpdatedAt = entry.Entity.CreatedAt;
                } else if (entry.State == EntityState.Modified) {
                    entry.Property(entity => entity.CreatedAt).IsModified = false;
                    entry.Entity.UpdatedAt = utcNow;
                }
            }
        }

        #endregion Methods
    }
}