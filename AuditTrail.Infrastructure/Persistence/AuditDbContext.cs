using AuditTrail.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuditTrail.Infrastructure.Persistence
{
    public sealed class AuditDbContext : DbContext
    {
        public AuditDbContext(DbContextOptions<AuditDbContext> options) : base(options) { }

        public DbSet<AuditRecord> AuditRecords => Set<AuditRecord>();
        public DbSet<AuditChange> AuditChanges => Set<AuditChange>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // AuditRecord
            modelBuilder.Entity<AuditRecord>(b =>
            {
                b.ToTable("AuditRecords");
                b.HasKey(x => x.Id);

                b.Property(x => x.UserId)
                 .HasMaxLength(256)
                 .IsRequired();

                b.Property(x => x.EntityName)
                 .HasMaxLength(256)
                 .IsRequired();

                b.Property(x => x.Action)
                 .IsRequired();

                b.Property(x => x.Timestamp)
                 .IsRequired();

                // Useful indexes for querying audits
                b.HasIndex(x => x.Timestamp);
                b.HasIndex(x => new { x.EntityName, x.Timestamp });
                b.HasIndex(x => new { x.UserId, x.Timestamp });

                b.HasMany(x => x.Changes)
                 .WithOne()
                 .HasForeignKey(c => c.AuditRecordId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // AuditChange
            modelBuilder.Entity<AuditChange>(b =>
            {
                b.ToTable("AuditChanges");
                b.HasKey(x => x.Id);

                b.Property(x => x.Path)
                 .HasMaxLength(1024)
                 .IsRequired();

                // OldValue/NewValue can be long JSON/text; leave unbounded by default
                b.Property(x => x.OldValue);
                b.Property(x => x.NewValue);

                b.HasIndex(x => x.AuditRecordId);
                b.HasIndex(x => x.Path);
            });
        }
    }
}
