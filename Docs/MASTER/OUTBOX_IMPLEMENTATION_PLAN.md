# Outbox Pattern Implementation Plan

## Status

Planning only. This document does not authorize implementation, migration execution, schema changes, or deployment.

## Sources Reviewed

- `Docs/MASTER/DDS_v1.0.md`
- `Docs/MASTER/AAS_v1.0.md`
- `backend/ARCHITECTURE.md`
- `backend/MaaChhatralaya.Domain/Entities/Notification.cs`
- `backend/MaaChhatralaya.Application/Services/NotificationService.cs`
- `backend/MaaChhatralaya.Persistence/Repositories/NotificationRepository.cs`
- `backend/MaaChhatralaya.Application/Services/FeeDueReminderService.cs`
- `backend/MaaChhatralaya.Application/Services/PromiseToPayReminderService.cs`
- `backend/MaaChhatralaya.Infrastructure/Services/FeeDueReminderWorker.cs`
- `backend/MaaChhatralaya.Infrastructure/Services/PromiseToPayReminderService.cs`
- `backend/MaaChhatralaya.Persistence/Contexts/HostelDbContext.cs`
- `backend/MaaChhatralaya.Persistence/UnitOfWork.cs`

## 1. Objective

Add a transactionally consistent outbox foundation for after-commit events while preserving:

- Clean Architecture boundaries
- PostgreSQL EF Core persistence
- Existing tenant isolation
- Existing notification recipient validation
- Existing unit-of-work transaction behavior
- Existing worker exception isolation and monitoring events

The initial foundation should support notification-related events only. It must not expand into idempotency, the permission framework, or a general Hangfire migration.

## 2. Architecture Decision

Use the existing `HostelDbContext` as the transactional writer.

1. Domain or application code raises an event envelope.
2. The persistence transaction adds one `OutboxMessage`.
3. The business change and outbox insert commit together.
4. A hosted dispatcher loads eligible pending rows.
5. The dispatcher dispatches through application handlers.
6. Notification handlers create tenant-valid notification rows.
7. Success marks the row processed.
8. Failure retains the row, increments attempts, sets a retry time, and records a sanitized error.

The outbox dispatcher is an Infrastructure hosted service, but its handlers should remain behind Application contracts. Domain entities must not reference EF or Infrastructure types.

## 3. Schema Design

Add an EF entity corresponding to the approved DDS technical table `outbox_messages`.

### Columns

| Column | Proposed type | Required | Purpose |
|---|---|---:|---|
| `Id` | `long/bigint` | Yes | Existing EF identity primary key |
| `EventId` | `Guid/uuid` | Yes | At-least-once delivery identity |
| `TenantId` | `long/bigint` | Yes | Tenant scope; nullable only for future approved platform events |
| `BranchId` | `long/bigint` | No | Optional business/branch scope |
| `EventName` | `varchar(100)` | Yes | Appendix M event name |
| `EventVersion` | `short/smallint` | Yes | Event payload contract version |
| `EntityType` | `varchar(50)` | No | Source entity name |
| `EntityId` | `bigint` | No | Source entity id |
| `ActorId` | `long/bigint` | No | Acting user id |
| `OccurredAtUtc` | `timestamptz` | Yes | UTC event occurrence time |
| `Payload` | `jsonb` | Yes | Small serialized envelope payload |
| `Status` | enum/string | Yes | `Pending`, `Processed`, or `Dead` |
| `AttemptCount` | `smallint` | Yes | Number of dispatch attempts |
| `NextAttemptAtUtc` | `timestamptz` | Yes | First eligible dispatch time |
| `ProcessedAtUtc` | `timestamptz` | No | Successful processing time |
| `LastError` | `varchar/text` | No | Sanitized operational error only |
| `LockedAtUtc` | `timestamptz` | No | Dispatcher claim time |
| `LockedBy` | `varchar(100)` | No | Instance/worker claim identifier |

The DDS-approved core columns are preserved. `LockedAtUtc` and `LockedBy` are implementation-supporting claims and require migration approval if retained. A row-lock or claim strategy may instead use a database transaction and short claim lease.

### EF Mapping

- Table: `OutboxMessages` in the initial EF convention, or explicitly `outbox_messages` if the migration adopts DDS naming.
- Unique index: `EventId`.
- Pending lookup index:
  - `Status`
  - `NextAttemptAtUtc`
  - `OccurredAtUtc`
- Optional tenant index:
  - `TenantId`
  - `Status`
  - `NextAttemptAtUtc`

No foreign key should force deletion or cascading behavior. Outbox rows are technical records and must survive source business data changes until retention cleanup.

Use string-backed status in the EF model or an explicit enum mapping. The migration must match the current PostgreSQL convention and must not silently introduce a separate enum without design confirmation.

## 4. Entity Design

Create a `OutboxMessage` domain entity in `MaaChhatralaya.Domain.Entities` or a persistence-specific technical entity only if existing architecture conventions require it.

The entity should expose immutable envelope fields and controlled state changes:

- `Create(...)`
- `MarkProcessed(...)`
- `ScheduleRetry(...)`
- `MarkDead(...)`

It must not expose a public direct mutation path for payload or status fields used by handlers. `EventId` should be `Guid` and remain unique.

Payload serialization should use typed application DTOs where practical. It must not contain:

- passwords
- tokens
- reset links
- full sensitive personal records
- provider credentials
- raw email or notification recipient secrets

The event envelope fields follow DDS/AAS: event id, name, version, tenant, optional branch, optional actor, occurrence time, entity type/id, and payload.

## 5. Application and Domain Contracts

Add the following foundation contracts:

```text
IOutboxWriter
IOutboxDispatcher
IOutboxEventHandler
OutboxEventEnvelope
OutboxDispatchResult
```

Responsibilities:

- `IOutboxWriter`: add an outbox event to the current EF transaction.
- `IOutboxDispatcher`: claim and dispatch pending events.
- `IOutboxEventHandler`: handle one registered event name.
- `OutboxEventEnvelope`: transport versioned event metadata and payload.

Keep the `IOutboxWriter` in Application contracts and implement it in Persistence or Application with EF only as an existing persistence abstraction. Do not let API controllers instantiate outbox entities directly.

Handler registration should be explicit and tested for duplicate event-name registrations.

## 6. Dispatcher Design

Add a hosted outbox dispatcher to Infrastructure or Worker hosting.

### Dispatch Loop

1. Wait until the configured dispatch interval.
2. Create a scoped `HostelDbContext`.
3. Set tenant context per event during processing.
4. Select pending rows whose `NextAttemptAtUtc <= now`.
5. Skip `Processed` and `Dead`.
6. Claim a bounded batch using PostgreSQL row locking or a short claimed-at lease.
7. Deserialize the envelope.
8. Find the exact registered handler.
9. Execute at least once.
10. On success, mark `Processed` and `ProcessedAtUtc`.
11. On retryable failure, increment attempt count and schedule the next attempt.
12. On terminal failure or unknown handler, mark `Dead`.

Claims must prevent repeated workers from handling the same row. The implementation can use `FOR UPDATE SKIP LOCKED` or a PostgreSQL advisory/lease strategy. The existing AAS explicitly prefers row locks that skip rows held by other workers.

The dispatcher should:

- process a bounded batch
- be cancellation-aware
- catch and isolate ordinary handler failures
- propagate cancellation normally
- emit existing structured worker/exception monitoring events
- use UTC consistently
- avoid logging payload or recipient PII

## 7. Retry Strategy

Use bounded exponential backoff with jitter.

Recommended initial foundation values:

| Attempt | Delay |
|---|---:|
| 1 | 5 seconds |
| 2 | 30 seconds |
| 3 | 2 minutes |
| 4 | 10 minutes |
| 5 | 30 minutes |
| 6+ | 60 minutes |

Terminal threshold:

- Maximum 10 attempts
- Mark `Dead` after the threshold
- Raise a structured monitoring/alert event
- Never silently discard the event

All retry values must be configuration-backed with safe startup validation. The implementation may vary these values after staging evidence.

Retryable failures include provider/network/timeout failures and transient database failures. Terminal failures include:

- unknown event name
- unsupported event version
- invalid envelope payload
- permanent recipient validation failure
- missing required handler configuration

## 8. Notification Integration

The notification module remains the handler side. Business modules should raise events rather than directly create notifications.

### Current direct integrations

The following currently write notifications directly:

- `NotificationService.CreateAsync`
- `FeeDueReminderService.ProcessRemindersAsync`
- `PromiseToPayReminderService.ProcessRemindersAsync`
- complaint, visitor, and fee payment flows that call notification behavior

The foundation phase should first introduce outbox infrastructure and one notification event handler. Migrating all direct notification writes should be a separate follow-up to avoid broad behavioral changes.

### Recommended foundation integration

1. Enqueue a typed notification event in the same database transaction as the initiating business change.
2. Dispatcher loads and deserializes the event.
3. Handler resolves the notification template and validated recipient set.
4. Handler writes a tenant-bound `Notification`.
5. Repository validates the active recipient belongs to the same tenant.
6. Handler marks the outbox row processed only after the notification commit succeeds.

At-least-once delivery requires handler deduplication by `EventId`. A processed notification should be detected or guarded by the event id before insert. The notification table may need an approved event/deduplication column or a separate event receipt table. The initial plan should not add a notification duplicate column until migration impact is reviewed.

The in-app notification foundation can be completed before SMS, WhatsApp, and email provider routing. Channel adapters remain future architecture.

### Existing reminders

- `FeeDueReminderService` and `PromiseToPayReminderService` should enqueue events instead of writing `Notification` rows directly.
- Reminder workers should update `ReminderSentAt` and enqueue in one transaction.
- The dispatcher should then create notification rows.
- Worker success means business state and outbox rows committed; it does not mean notification delivery succeeded.

Existing reminder worker names and monitoring event names can remain. Add outbox-specific events for dispatch start, completion, failure, retry, dead-letter, and skipped claims.

## 9. Event Catalog Impact

Before implementation, event names used by the outbox must exist in the authoritative Appendix M catalogue.

The fee-due and promise-to-pay reminder behavior has existing code names, but those exact event names were not identified in the reviewed architecture excerpts. Implementation must not invent an event name casually.

For the foundation, confirm or add these through the approved specification process:

- event name
- event version
- payload fields
- tenant and branch scope
- actor
- entity type and entity id
- audit relationship

No PRD, DDS, AAS, or API Specification modification is included in this implementation plan phase.

## 10. Migration Impact

Create one additive EF Core migration for the outbox table and indexes.

Required migration decisions:

- table name and column naming
- PostgreSQL status representation
- JSON payload column type
- unique `EventId` constraint
- pending lookup index
- tenant lookup index
- optional claim columns
- retention/maintenance process
- rollback behavior

Do not alter existing notification or reminder migrations.

Before applying to a persistent database:

- create a verified database backup
- execute migration safety review
- verify forward migration
- test rollback or restore separately
- apply to Development only after approved migration alignment
- require staging approval before Production

The migration must remain additive and must not backfill business notifications.

No migration should be generated or applied during planning.

## 11. Transaction and Unit-of-Work Integration

Reuse `IUnitOfWork.ExecuteInTransactionAsync(...)` for business operations that raise outbox events.

The transaction must:

- set the tenant context before writes
- add the business entity change
- add the outbox row
- save all changes
- commit once
- roll back both on failure

Avoid calling `SaveChangesAsync` multiple times inside the operation. The existing reminder services currently use separate repository saves and are the primary integration refactor target.

The dispatcher should not use the request/current-user unit of work. It must set tenant context directly for each outbox row or create a system context that never falls outside tenant boundaries.

## 12. Multi-Tenancy and Security

- Every tenant event must carry `TenantId`.
- Platform events require an explicit approval and nullable tenant support.
- Dispatcher queries must include tenant scope when processing tenant events.
- Notification handlers must revalidate recipients through `NotificationRepository` or an equivalent tenant-safe repository.
- SUPER_ADMIN context must not bypass same-tenant recipient rules.
- Payload logs must be prohibited.
- Tenant IDs and event ids may be structured operational fields.
- Security events must not expose actor names, recipient addresses, tokens, or provider credentials.

## 13. Worker Reliability

The outbox dispatcher should follow existing worker patterns:

- configuration switch, such as `BackgroundWorkers:OutboxEnabled`
- startup log for enabled/disabled state
- start, completed, failed, and retry monitoring events
- cancellation propagation
- ordinary exception isolation
- bounded batch size
- configurable interval
- PostgreSQL lock/lease behavior
- no notification burst from duplicate replay

The existing `BackgroundWorkers:Enabled` switch should disable both reminder and outbox workers consistently when a controlled isolation environment requires no background processing.

## 14. Test Strategy

### Unit Tests

- event envelope serialization/deserialization
- unique event ID behavior
- retry delay calculation
- terminal attempt threshold
- unknown/duplicate handler rejection
- pending eligibility calculation
- payload does not include secrets
- tenant and branch context propagation

### Persistence/Integration Tests

- business change and outbox insert commit together
- business change and outbox insert roll back together
- transaction retry does not duplicate outbox by event id
- pending event selection
- claimed-row skip behavior
- processed event is not dispatched twice
- failed event schedules retry
- terminal event becomes dead
- tenant cross-read and cross-write are denied
- notification recipient remains active and same tenant
- reminder `ReminderSentAt` and outbox commit atomically

### Testcontainers

Keep disposable PostgreSQL integration coverage.

Required cases:

- dispatcher processes a single event once under concurrent worker instances
- retry state survives process restart
- unknown event is marked dead and monitored
- tenant event only reaches same-tenant notification handlers
- reminder event generates one notification under at-least-once replay
- outbox table migration applies and reverses according to migration policy

### Validation Baseline

Before implementation is considered complete:

- build succeeds
- 189 existing integration tests remain passing, unless an approved test set expands them
- new focused outbox tests pass
- migration safety passes
- secret scan passes
- no production database is used by integration tests

## 15. Rollout Sequence

1. Create and approve event catalog mappings.
2. Add outbox entity, EF mapping, repository/writer contract, and migration.
3. Add unit tests for envelope and retry behavior.
4. Add dispatcher and dispatch integration tests.
5. Integrate one low-risk notification event first.
6. Integrate fee-due reminder events.
7. Integrate promise-to-pay reminder events.
8. Move additional notification-producing modules to outbox events.
9. Add channel adapter foundation only after in-app notification behavior is stable.
10. Monitor retry/dead rows before enabling every notification producer.

This sequence keeps direct notification API behavior stable while gradually moving after-commit behavior off direct writes.

## 16. Migration, Cleanup, and Monitoring

### Retention

The approved DDS design requires maintenance purge after the retention period. Retention period is not being invented here.

The implementation plan should later define:

- processed-row retention
- dead-row retention
- purge role/identity
- purge audit behavior
- tenant scope
- platform-row scope

### Monitoring

Track:

- pending backlog
- oldest pending event age
- retry count
- dead count
- dispatch duration
- success/failure count by event name and tenant
- worker enabled/disabled state
- duplicate skips

Alerts should fire for sustained backlog growth and any event marked dead.

## 17. Explicitly Deferred

- Idempotency foundation
- Permission framework
- Hangfire/Quartz migration
- SMS and WhatsApp provider integrations
- Notification status model expansion
- Cross-instance distributed scheduling beyond outbox claims
- Table backup/retention automation
- PRD/DDS/AAS/API Specification changes
- Production migration execution
- Source implementation
