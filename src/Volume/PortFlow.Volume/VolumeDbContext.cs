using Microsoft.EntityFrameworkCore;
using PortFlow.Shared.Persistence;

namespace PortFlow.Volume;

public sealed class VolumeDbContext(DbContextOptions<VolumeDbContext> options) : DbContext(options)
{
    public DbSet<VolumePeriod> Periods => Set<VolumePeriod>();
    public DbSet<VolumeRecord> Records => Set<VolumeRecord>();
    public DbSet<BillingHold> Holds => Set<BillingHold>();
    public DbSet<VolumeImportBatch> ImportBatches => Set<VolumeImportBatch>();
    public DbSet<PeriodLockHistory> LockHistory => Set<PeriodLockHistory>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("volume");
        b.Entity<VolumePeriod>(e =>
        {
            e.ToTable("volume_period");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Status).HasConversion<string>();
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasIndex(x => new { x.ContractId, x.PeriodFrom, x.PeriodTo }).IsUnique();
            e.HasMany(x => x.Records).WithOne().HasForeignKey(x => x.PeriodId);
            e.HasMany(x => x.Holds).WithOne().HasForeignKey(x => x.PeriodId);
        });
        b.Entity<VolumeRecord>(e => { e.ToTable("volume_record"); e.HasKey(x=>x.Id); e.Property(x=>x.Id).ValueGeneratedNever(); e.Property(x=>x.Source).HasConversion<string>(); e.Property(x=>x.Status).HasConversion<string>(); e.Property(x=>x.RecordKind).HasConversion<string>(); e.Property(x=>x.Version).IsConcurrencyToken(); e.HasIndex(x=>new{x.PeriodId,x.Source,x.Reference}).IsUnique(); });
        b.Entity<BillingHold>(e => { e.ToTable("billing_hold"); e.HasKey(x=>x.Id); e.Property(x=>x.Id).ValueGeneratedNever(); e.HasIndex(x => new { x.PeriodId, x.SheetId }).IsUnique().HasFilter("released_at IS NULL"); });
        b.Entity<VolumeImportBatch>(e =>
        {
            e.ToTable("import_batch");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Status).HasConversion<string>();
            e.Property(x => x.Errors).HasColumnType("jsonb");
            e.Property(x => x.StagedRows).HasColumnType("jsonb");
            e.HasIndex(x => new { x.PeriodId, x.Sha256 }).IsUnique().HasFilter("status = 'VALIDATED'");
        });
        b.Entity<PeriodLockHistory>(e =>
        {
            e.ToTable("period_lock_history");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedOnAdd();
            e.Property(x => x.ReferenceId).HasColumnName("ref_id");
            e.HasIndex(x => new { x.PeriodId, x.At });
        });
        b.ApplyAggregateRootConventions();
    }
}
