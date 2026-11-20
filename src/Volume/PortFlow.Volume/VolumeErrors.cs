using System.Net;
using PortFlow.Shared.Domain;

namespace PortFlow.Volume;

public static class VolumeErrors
{
    private static ErrorCode Code(string name, HttpStatusCode status, string title) => new(name, status, title);

    public static readonly ErrorCode PeriodNotFound = Code("VOL_PERIOD_NOT_FOUND", HttpStatusCode.NotFound, "Volume period not found");
    public static readonly ErrorCode RecordNotFound = Code("VOL_RECORD_NOT_FOUND", HttpStatusCode.NotFound, "Volume record not found");
    public static readonly ErrorCode ContractNotBillable = Code("VOL_CONTRACT_NOT_BILLABLE", HttpStatusCode.UnprocessableContent, "Contract is not billable");
    public static readonly ErrorCode PeriodOutsideContract = Code("VOL_PERIOD_OUTSIDE_CONTRACT", HttpStatusCode.UnprocessableContent, "Period is outside the contract validity");
    public static readonly ErrorCode PeriodOverlap = Code("VOL_PERIOD_OVERLAP", HttpStatusCode.Conflict, "Volume periods cannot overlap");
    public static readonly ErrorCode PeriodLocked = Code("VOL_PERIOD_LOCKED", HttpStatusCode.Conflict, "The volume period is locked");
    public static readonly ErrorCode InvalidTransition = Code("VOL_INVALID_TRANSITION", HttpStatusCode.Conflict, "Invalid volume period transition");
    public static readonly ErrorCode PendingRecords = Code("VOL_PENDING_RECORDS", HttpStatusCode.Conflict, "Pending records must be reconciled before locking");
    public static readonly ErrorCode PeriodHeld = Code("VOL_PERIOD_HELD_BY_BILLING", HttpStatusCode.Conflict, "The period is held by Billing");
    public static readonly ErrorCode PeriodNotLocked = Code("VOL_PERIOD_NOT_LOCKED", HttpStatusCode.Conflict, "The volume period is not locked");
    public static readonly ErrorCode PeriodChanged = Code("VOL_PERIOD_CHANGED_SINCE_CALC", HttpStatusCode.Conflict, "The period changed since calculation");
    public static readonly ErrorCode ReopenReasonRequired = Code("VOL_REOPEN_REASON_REQUIRED", HttpStatusCode.UnprocessableContent, "A reason of at least 10 characters is required");
    public static readonly ErrorCode RecordInvalid = Code("VOL_RECORD_INVALID", HttpStatusCode.UnprocessableContent, "Volume record is invalid");
    public static readonly ErrorCode UnknownService = Code("VOL_UNKNOWN_SERVICE", HttpStatusCode.UnprocessableContent, "Service does not exist or is inactive");
    public static readonly ErrorCode UomMismatch = Code("VOL_UOM_MISMATCH", HttpStatusCode.UnprocessableContent, "UOM does not match the service catalog");
    public static readonly ErrorCode DateOutOfPeriod = Code("VOL_DATE_OUT_OF_PERIOD", HttpStatusCode.UnprocessableContent, "Record date is outside the period");
    public static readonly ErrorCode DuplicateReference = Code("VOL_DUPLICATE_REFERENCE", HttpStatusCode.Conflict, "Duplicate reference in batch");
    public static readonly ErrorCode BatchTooLarge = Code("VOL_BATCH_TOO_LARGE", HttpStatusCode.RequestEntityTooLarge, "Batch exceeds 2,000 records");
    public static readonly ErrorCode VersionConflict = Code("VOL_RECORD_VERSION_CONFLICT", HttpStatusCode.Conflict, "Record was changed by another user");
    public static readonly ErrorCode PeriodDeleteNotAllowed = Code("VOL_PERIOD_DELETE_NOT_ALLOWED", HttpStatusCode.Conflict, "Only an unused OPEN period can be deleted");
    public static readonly ErrorCode PeriodNotEmpty = Code("VOL_PERIOD_NOT_EMPTY", HttpStatusCode.Conflict, "Period contains volume records");
    public static readonly ErrorCode ImportDuplicateFile = Code("VOL_IMPORT_DUPLICATE_FILE", HttpStatusCode.Conflict, "This file was already imported for the period");
    public static readonly ErrorCode ImportNotValidated = Code("VOL_IMPORT_NOT_VALIDATED", HttpStatusCode.Conflict, "Only a validated import can be committed");
    public static readonly ErrorCode ImportNotFound = Code("VOL_IMPORT_NOT_FOUND", HttpStatusCode.NotFound, "Import batch not found");
    public static readonly ErrorCode ImportAlreadyCommitted = Code("VOL_IMPORT_ALREADY_COMMITTED", HttpStatusCode.Conflict, "Committed import cannot be discarded");
    public static readonly ErrorCode FileTooLarge = Code("VOL_FILE_TOO_LARGE", HttpStatusCode.RequestEntityTooLarge, "Import file exceeds 10 MB");
    public static readonly ErrorCode FileTypeNotAllowed = Code("VOL_FILE_TYPE_NOT_ALLOWED", HttpStatusCode.UnsupportedMediaType, "Only CSV and XLSX files are supported");

    public static DomainException Exception(ErrorCode code, string? detail = null, IReadOnlyDictionary<string, object?>? args = null) =>
        new(code, detail ?? code.Title, args ?? new Dictionary<string, object?>());

    public static DomainException Invalid(string detail) => Exception(RecordInvalid, detail);
}
