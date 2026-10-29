using Microsoft.EntityFrameworkCore;
using PortFlow.Shared.Persistence;

namespace PortFlow.Volume;

public sealed class VolumeDbContext(DbContextOptions<VolumeDbContext> options) : DbContext(options)
{
    public DbSet<VolumePeriod> Periods => Set<VolumePeriod>();
    public DbSet<VolumeRecord> Records => Set<VolumeRecord>();
    public DbSet<BillingHold> Holds => Set<BillingHold>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("volume");
        b.Entity<VolumePeriod>(e => { e.ToTable("volume_period"); e.HasKey(x=>x.Id); e.Property(x=>x.Id).ValueGeneratedNever(); e.Property(x=>x.Status).HasConversion<string>(); e.Property(x=>x.Version).IsConcurrencyToken(); e.HasIndex(x=>new {x.ContractId,x.PeriodFrom,x.PeriodTo}).IsUnique(); });
        b.Entity<VolumeRecord>(e => { e.ToTable("volume_record"); e.HasKey(x=>x.Id); e.Property(x=>x.Id).ValueGeneratedNever(); e.Property(x=>x.Source).HasConversion<string>(); e.Property(x=>x.Status).HasConversion<string>(); e.Property(x=>x.Version).IsConcurrencyToken(); e.HasIndex(x=>new{x.PeriodId,x.Source,x.Reference}).IsUnique(); });
        b.Entity<BillingHold>(e => { e.ToTable("billing_hold"); e.HasKey(x=>x.Id); e.Property(x=>x.Id).ValueGeneratedNever(); });
        b.ApplyAggregateRootConventions();
    }
}
