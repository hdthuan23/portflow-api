using NodaTime;
using PortFlow.Shared.Security;

namespace PortFlow.ESign.Api;

public sealed record SignerSpec(Guid UserId, string Name, string Email, int Order);
public sealed record RenderedDocument(byte[] Content, string FileName);
public sealed record SignableDocument(string DocumentType, Guid Id, string Status, bool RequiresESign,
    Guid OwnerDepartmentId, IReadOnlyList<SignerSpec> Signers);

// Implementations belong to document modules; all callbacks participate in the caller's DbSession transaction.
public interface ISignableDocumentHandler
{
    string DocumentType { get; }
    Task<SignableDocument> LoadForSigningAsync(Guid id, CancellationToken ct);
    Task CheckReadAsync(Guid id, ICurrentUser actor, CancellationToken ct);
    Task CheckSendAsync(Guid id, ICurrentUser actor, CancellationToken ct);
    Task OnSigningStartedAsync(Guid id, Guid sessionId, CancellationToken ct);
    Task OnSignedAsync(Guid id, Guid sessionId, Guid fileId, string sha256, CancellationToken ct);
    Task OnSigningFailedAsync(Guid id, Guid sessionId, string reason, CancellationToken ct);
}
public interface IDocumentRenderer
{
    string DocumentType { get; }
    Task<RenderedDocument> RenderAsync(Guid documentId, CancellationToken ct);
}
public interface ISigningService
{
    Task<Guid> RequestAsync(string documentType, Guid documentId, ICurrentUser actor, CancellationToken ct = default);
    Task<SigningSessionView?> LatestAsync(string documentType,Guid documentId,ICurrentUser actor,CancellationToken ct=default);
}
public sealed record SigningEventView(long Id, string Source, string? ProviderEventId, string? FromStatus,
    string ToStatus, bool Applied, Instant At);
public sealed record SigningSessionView(Guid Id, string DocumentType, Guid DocumentId, string Provider,
    string? EnvelopeId, string Status, Guid FileId, string FileSha256, Guid? SignedFileId,
    string? SignedFileSha256, int Attempt, Instant NextAttemptAt, string? LastError, Instant ExpiresAt,
    Instant CreatedAt, long Version, IReadOnlyList<SignerSpec> Signers, IReadOnlyList<SigningEventView> Timeline);
