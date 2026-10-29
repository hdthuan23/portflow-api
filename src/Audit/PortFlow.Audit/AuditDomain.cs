using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PortFlow.Shared.Persistence;

namespace PortFlow.Audit;
public enum AuditKind { BUSINESS, TECHNICAL, SECURITY }
public sealed class AuditEntry
{
    public long Id { get; set; } public DateTimeOffset OccurredAt { get; set; } public AuditKind Kind { get; set; }
    public Guid? ActorId { get; set; } public string ActorNameSnapshot { get; set; } = "Hệ thống";
    public Guid? OnBehalfOf { get; set; } public string EntityType { get; set; } = ""; public Guid EntityId { get; set; }
    public string RootType { get; set; } = ""; public Guid RootId { get; set; } public string Action { get; set; } = "";
    public string? FromStatus { get; set; } public string? ToStatus { get; set; } public string? Note { get; set; }
    public string? CorrelationId { get; set; } public string? Before { get; set; } public string? After { get; set; }
    public string? Payload { get; set; } public string PrevHash { get; set; } = new('0', 64); public string Hash { get; set; } = "";
}
public sealed record AuditRecord(AuditKind Kind, Guid? ActorId, string ActorNameSnapshot, string EntityType, Guid EntityId, string RootType, Guid RootId, string Action, string? FromStatus = null, string? ToStatus = null, string? Note = null, string? CorrelationId = null, object? Before = null, object? After = null, object? Payload = null);
public interface IAuditAppender
{
    Task AppendAsync(AuditRecord record, CancellationToken ct = default);
}
public sealed class AuditDbContext(DbContextOptions<AuditDbContext> options) : DbContext(options)
{
    public DbSet<AuditEntry> Entries => Set<AuditEntry>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema("audit"); b.Entity<AuditEntry>(e => { e.ToTable("audit_entry"); e.HasKey(x => x.Id); e.Property(x=>x.Kind).HasConversion<string>(); e.Property(x=>x.PrevHash).HasMaxLength(64).IsFixedLength(); e.Property(x=>x.Hash).HasMaxLength(64).IsFixedLength(); e.Property(x=>x.Before).HasColumnType("jsonb"); e.Property(x=>x.After).HasColumnType("jsonb"); e.Property(x=>x.Payload).HasColumnType("jsonb"); e.HasIndex(x=>new{x.RootType,x.RootId,x.OccurredAt}); e.HasIndex(x=>new{x.EntityType,x.EntityId,x.OccurredAt}); });
    }
}
public sealed class AuditAppender(AuditDbContext db, ITransactionRunner tx) : IAuditAppender
{
    public Task AppendAsync(AuditRecord record, CancellationToken ct = default) => tx.ExecuteAsync(async token =>
    {
        var last = await db.Entries.OrderByDescending(x=>x.Id).FirstOrDefaultAsync(token);
        var entry = ToEntry(record, (last?.Hash) ?? new string('0',64), DateTimeOffset.UtcNow, (last?.Id ?? 0)+1);
        db.Entries.Add(entry); await db.SaveChangesAsync(token);
    }, ct);
    internal static AuditEntry ToEntry(AuditRecord r, string prev, DateTimeOffset at, long id)
    {
        var e = new AuditEntry { Id=id, OccurredAt=at, Kind=r.Kind, ActorId=r.ActorId, ActorNameSnapshot=r.ActorNameSnapshot,
            EntityType=r.EntityType, EntityId=r.EntityId, RootType=r.RootType, RootId=r.RootId, Action=r.Action, FromStatus=r.FromStatus,
            ToStatus=r.ToStatus, Note=r.Note, CorrelationId=r.CorrelationId, Before=Json(r.Before), After=Json(r.After), Payload=Json(r.Payload), PrevHash=prev };
        e.Hash = HashChain.Compute(e); return e;
    }
    private static string? Json(object? value) => value is null ? null : JsonSerializer.Serialize(value);
}
public static class HashChain
{
    public static string Compute(AuditEntry e)
    {
        var canonical = string.Join('|', e.Id, e.OccurredAt.UtcDateTime.ToString("O"), e.Kind, e.ActorId, e.ActorNameSnapshot, e.OnBehalfOf,
            e.EntityType,e.EntityId,e.RootType,e.RootId,e.Action,e.FromStatus,e.ToStatus,e.Note,e.CorrelationId,e.Before,e.After,e.Payload);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(e.PrevHash + canonical))).ToLowerInvariant();
    }
}
