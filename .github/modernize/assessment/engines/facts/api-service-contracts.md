# API & Service Communication Contracts

The current backend exposes a modular ASP.NET Core API for Volume and Audit. Communication is synchronous HTTP for user operations, with shared transaction and event infrastructure prepared for later asynchronous integrations.

## Service Catalog

| Service | Port | Category | Purpose |
|---|---:|---|---|
| PortFlow.Host | 8080 API / 8081 worker | API Layer | Hosts Identity, Workflow, Volume and Audit endpoints |
| Volume module | Host | Business | Manages volume periods, records, locking and billing holds |
| Audit module | Host | Business | Stores append-only audit entries and verifies hash-chain integrity |
| PostgreSQL | 5432 | Infrastructure | Persistence for shared, identity, workflow, volume and audit schemas |
| RabbitMQ | 5672 | Infrastructure | Shared outbox/event transport prepared for module integrations |

## API Endpoints Inventory

| Service | Method | Path | Request Type | Response Type |
|---|---|---|---|---|
| Volume | POST | `/api/v1/volume-periods` | `CreatePeriodRequest` | `PeriodResponse` |
| Volume | GET | `/api/v1/volume-periods/{id}` | Path `id` | `PeriodResponse` |
| Volume | POST | `/api/v1/volume-periods/{id}/records:batch` | `RecordRequest[]` | `BatchResult` |
| Volume | POST | `/api/v1/volume-periods/{id}/lock` | Path `id` | `PeriodResponse` |
| Volume | POST | `/api/v1/volume-periods/{id}/reopen` | `ReopenRequest` | `PeriodResponse` |
| Volume | POST | `/api/v1/volume-periods/{id}/holds` | `HoldRequest` | `200` |
| Volume | DELETE | `/api/v1/volume-periods/{id}/holds/{sheetId}` | Path parameters | `204` |
| Audit | GET | `/api/v1/audit/timeline` | Query `rootType`, `rootId` | `AuditEntry[]` |
| Audit | GET | `/api/v1/audit` | Query entity filters | `AuditEntry[]` |
| Audit | GET | `/api/v1/audit/{id}` | Path `id` | `AuditEntry` |
| Audit | POST | `/api/v1/audit/verify-chain` | `VerifyRequest` | `VerifyResult` |

The broader specifications describe additional list, record editing, import, lock-history and export endpoints that are not yet implemented in the current backend.

## Management & Observability Endpoints

| Service | Endpoint | Custom Metrics |
|---|---|---|
| Host | Shared actuator/health endpoints | Shared Prometheus metrics and outbox gauges |

## DTOs & Contracts

Volume contracts include `CreatePeriodRequest`, `RecordRequest`, `PeriodResponse`, `BatchResult`, `ReopenRequest` and `HoldRequest`. `IVolumePeriodGuard` is the replaceable synchronous contract for future Billing integration, while `IServiceCatalogQuery` is the replaceable contract for future Pricing integration.

Audit contracts include `AuditRecord`, `AuditEntry`, `VerifyRequest` and `VerifyResult`. `IAuditAppender` is the replaceable write contract for business, technical and security audit producers.

The API uses ASP.NET Core JSON serialization with camelCase naming. C# records are used for request and response DTOs where applicable; persistence entities are service-level models and should not be treated as frontend mutation models.

## Communication Patterns

- User operations use synchronous HTTP calls to the single Host process.
- Volume persistence uses EF Core and the shared transaction runner.
- Audit persistence uses the shared transaction runner and PostgreSQL.
- Shared outbox/RabbitMQ infrastructure is available for future `VolumePeriodLocked`, `VolumePeriodReopened` and audit event integrations.
- No gateway aggregation, service discovery, circuit breaker or explicit retry policy is currently implemented for Volume or Audit.
- Authentication and permission authorization are implemented through Keycloak JWT and permission policies. TLS is environment-dependent and is not configured by these modules.
- Contract, Pricing and Billing are currently represented by replaceable interfaces or are not yet present. Frontend clients should use adapters and feature flags for the specified-but-unimplemented endpoints.

## Service Technology Matrix

| Service | Web | Data Access | Discovery | Gateway | Actuator | Cache | Metrics |
|---|---|---|---|---|---|---|---|
| PortFlow.Host | ASP.NET Core MVC | EF Core, Dapper | None | None | Shared health/actuator | None | Prometheus/shared metrics |
| Volume | ASP.NET Core controller | EF Core PostgreSQL | N/A | N/A | Host | None | Host |
| Audit | ASP.NET Core controller | EF Core PostgreSQL | N/A | N/A | Host | None | Host |

## Service Communication Sequence

<!-- mermaid-checked: every participant uses `participant Id as "Label"`, no \n in aliases/messages/notes, every alt/opt/loop closed by end, no `:` inside any alias -->
```mermaid
sequenceDiagram
    participant Client as "Frontend Client"
    participant Host as "PortFlow Host"
    participant Volume as "Volume Module"
    participant Audit as "Audit Module"
    participant DB as "PostgreSQL"

    Client->>Host: POST /volume-periods/{id}/lock
    Host->>Volume: Lock period command
    Volume->>DB: Read period and pending records
    alt Period can be locked
        Volume->>DB: Update period and increment lockSeq
        Volume-->>Host: PeriodResponse LOCKED
        Host-->>Client: 200 PeriodResponse
    else Pending records or invalid state
        Volume-->>Host: Business error
        Host-->>Client: 409 ProblemDetails
    end
    Client->>Host: GET /audit/timeline
    Host->>Audit: Query timeline
    Audit->>DB: Read audit entries
    DB-->>Audit: AuditEntry list
    Audit-->>Host: Timeline response
    Host-->>Client: 200 AuditEntry list
```
