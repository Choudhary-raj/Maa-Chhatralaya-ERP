Application Architecture Specification (AAS) v1.0

Maa Chhatralaya Management Software (SaaS-ready). This document says how the application is built: its layers, modules, security, data access, shared services and deployment. It follows the frozen PRD v1.0 and the frozen Database Design Specification (DDS) v1.0 and adds no new product features. Status: frozen, Version 1.0. Open business decisions: A6 (support grant length) and A8 (cloud provider).

| Item | Value |
| Source documents | PRD v1.0 (Appendices K to O), DDS v1.0 |
| Pending business decisions | #10 audit retention periods, #12 capacity targets |
| Decisions that need confirmation | A6 (support grant length), A8 (cloud provider) and the proposals still open in 7.1 |
| Next documents | API Specification, then Implementation Plan |

Contents

1. Solution Structure
2. Module Boundaries
3. Security Architecture
4. Data Access Architecture
5. Cross-Cutting Concerns
6. Deployment Architecture
7. Decisions, Additions to the DDS and Requirement Traceability

---

1. Solution Structure

1.1 Principles

1. Business rules live in the Domain and Application layers, never only in the screen and never only in SQL. The database still enforces the rules that must hold even if the application has a bug (DDS constraints, row-level security).
2. Dependencies point inward. Outer layers know inner layers; inner layers never know outer ones.
3. The tenant always comes from the validated token, never from a request body or URL.
4. One use case is one transaction. Nothing is half-saved.
5. No hard delete. Status changes only, as in the PRD and DDS.
6. Events use the names in Appendix M and audit rules come from Appendix N.

1.2 The Layers

| Layer | Responsibility | May depend on | Must not contain |
| API | HTTP endpoints, authentication and authorization attributes, request and response shapes, the standard response format (PRD C5), Swagger documentation, wiring of all other layers at start-up | Application, Shared | Business rules, database code |
| Application | One handler per use case (command or query), input validation (FluentValidation), checks such as Owner-only actions, orchestration, domain event dispatch, and the interfaces (ports) that outer layers implement | Domain, Shared | Framework code for web, database or external services |
| Domain | Entities, value objects, the enums of Appendix K, state machines (PRD C2), business invariants, domain events (Appendix M) | Shared (constants only) | Any framework, database or web type |
| Persistence | EF Core database context, entity mapping to the DDS tables, repositories, migrations, the row-level-security context setter, interceptors for audit and row version, read queries on the materialized views | Application, Domain | Business decisions |
| Infrastructure | Adapters to the outside world: SMS, WhatsApp and email gateways, object storage, Redis cache, password hashing, background job host, system clock | Application, Domain | Business decisions |
| Shared | Error codes, result types, constants, small utilities | None | Business rules |

Dependency rule in one line: API → Application → Domain. Persistence and Infrastructure implement interfaces that Application defines. Only the API project, at start-up, knows all of them.

1.3 Projects

The solution keeps the six projects already in use: Api, Application, Domain, Infrastructure, Persistence, Shared. Inside Application, Domain and Persistence the code is grouped by module (Part 2), not by technical type, so a module's files sit together.

| Project | Folder layout inside |
| Domain | <Module>/Entities, <Module>/Events, <Module>/Rules, Enums (Appendix K) |
| Application | <Module>/Commands, <Module>/Queries, <Module>/Validators, <Module>/Interfaces, Common |
| Persistence | Configurations/<Module>, Repositories/<Module>, Migrations, Interceptors, ReadModels |
| Infrastructure | Notifications, Storage, Caching, Security, Jobs, Time |
| Api | Endpoints/<Module>, Auth, Middleware, Configuration |

Tests: unit tests for Domain and Application, integration tests against a real PostgreSQL for Persistence, and API tests for endpoints, security and tenant isolation.

1.4 Front End

The screens are a separate Next.js and React application in TypeScript with Tailwind. It talks only to the API, never to the database. Screens follow the role navigation in PRD D3: Owner and Accountant desktop first; Warden, Runner and Parent mobile first as responsive web pages. Native mobile apps are a later phase (PRD E9).

1.5 Technology Choices

| Area | Choice | Status |
| Language and runtime | C# on .NET (the current solution) | Existing |
| Web framework | ASP.NET Core, REST with JSON | Existing |
| Database | PostgreSQL through EF Core and Npgsql | Existing and per DDS |
| Validation | FluentValidation | Existing |
| Logging | Serilog | Existing |
| API documentation | Swagger (OpenAPI) | Existing |
| Authentication | JWT access and refresh tokens | Existing, specified in Part 3 |
| Cache | Redis | Per PRD I3 |
| File storage | Object storage (Azure Blob or AWS S3) | Per PRD I3, cloud still to choose |
| Use-case dispatch | One handler class per use case; a mediator library is optional | To confirm (Part 7) |
| Background jobs | Hosted services inside the worker process; Hangfire later if needed | Decided (A7) |

---

2. Module Boundaries

2.1 Style

The application is a modular monolith: one deployable program, internally divided into modules with strict boundaries. This fits a small team and one pilot site, and a module can later be split into its own service if scale demands it.

2.2 Modules and What They Own

Each module is the only writer of its tables. Tables are those of the DDS.

| Module | Owns tables | Main events (Appendix M category) |
| Platform and Subscriptions | tenants, subscription_plans, tenant_subscriptions, usage_metrics, support_access_requests | Subscriptions, Support Access |
| Identity and Access | users, system_roles, user_sessions | System (login, session) |
| Property | branches, branch_settings, buildings, floors, flats, rooms, beds, bed_shift_history | Property |
| Admissions | customers, guardians, admissions, academic_sessions, consents | Admissions, Academic Sessions |
| Attendance and Gate | attendance_logs, leave_requests, visitors | Attendance, Leave, Visitors |
| Meals and Delivery | meal_plans, meal_plan_slots, customer_meal_plans, meal_eligibility, container_deliveries | Meals and Delivery |
| Inventory and Vendors | stock_items, stock_transactions, vendors | Inventory and Vendors |
| Fees and Deposits | fee_installments, security_deposits, pdc_register, discount_requests, penalty_waivers | Fees and Deposits, PDC |
| Accounting | account_heads, ledgers, vouchers, voucher_entries, period_locks | Accounting |
| Staff | staff, staff_floor_scopes, staff_attendance, staff_handovers | Staff |
| Incidents and Maintenance | incidents, maintenance_tickets | Incidents and Maintenance |
| CRM | leads, lead_follow_ups | Admissions (lead events) |
| Workflow | tasks, approval_requests | Tasks, Approvals |
| Notifications | notifications | Notifications |
| Documents | document_vault | none (audited through the owning module) |
| Audit | audit_logs | Audit |

2.3 Rules Between Modules

1. A module reads and writes only its own tables. To read another module's data it calls that module's query interface; to change it, that module's command interface.
2. Accounting is the only writer of vouchers. Fees, Inventory, Incidents and others ask Accounting to post a voucher through a posting interface; Accounting checks period locks and balance, and posts in the caller's transaction.
3. Property is the only writer of bed state. Admissions, Maintenance and checkout ask Property to change a bed's state, so the bed lifecycle (PRD C2) lives in one place.
4. Audit is called by every module through one interface and writes in the same transaction.
5. Notifications is never called directly for business flow. Modules raise events; Notifications reacts to them (Part 5).
6. Identity and Access is a dependency of everything but depends on no business module.
7. Cycles between modules are not allowed. If two modules need each other, the shared part moves to a third module or becomes an event.

2.4 Who May Call Whom

| Module | May call |
| Admissions | Property, Fees and Deposits, Documents, Audit |
| Fees and Deposits | Accounting, Admissions (read), Workflow, Audit |
| Accounting | Audit |
| Attendance and Gate | Admissions (read), Meals and Delivery, Audit |
| Meals and Delivery | Admissions (read), Attendance and Gate (read), Inventory and Vendors (read), Audit |
| Inventory and Vendors | Accounting, Audit |
| Incidents and Maintenance | Property, Accounting, Documents, Audit |
| Staff | Identity and Access, Audit |
| CRM | Admissions, Audit |
| Workflow | Audit, and the module owning the approved item through a registered handler |
| Property | Audit |
| Platform and Subscriptions | Identity and Access, Audit |
| Notifications, Documents, Audit, Identity and Access | Only their own infrastructure and Audit where applicable |

The mapping is enforced in code by architecture tests that fail the build if a module reaches into another module's tables or internal classes.

---

3. Security Architecture

3.1 Overview

Security has four independent walls. A mistake in one wall must not open the data.

| Wall | What it does | Where it lives |
| Identity | Proves who the caller is and that the session is still valid | Identity and Access module, JWT, user_sessions |
| Permission | Decides what that role may do and where (branch, floor) | Application layer policies |
| Business authority | Owner-only and approval rules from the override matrix | Application and Domain layers |
| Data isolation | Stops one tenant reading another's rows even if code is wrong | PostgreSQL row-level security |

3.2 Login, JWT and Refresh Tokens

Login steps

1. The user sends tenant code, username and password. Parents and students use the same flow with their own accounts.
2. The server finds the tenant and user, checks the password hash, and checks that login_status is Active, the tenant is Active and the subscription is valid.
3. It creates a user_sessions row and returns a short-lived access token and a refresh token.
4. It records the event: UserLoggedIn, or LoginFailed (audited).

Access token (JWT, signed): carries only what is needed on every call.

| Claim | Meaning |
| user id | The user |
| tenant id | The tenant, or none for platform users |
| role code | The user's role |
| user type | Platform, Staff, Parent or Student |
| session key | Matches user_sessions.session_key; used to check revocation |
| expiry | Short life |

Branch and floor scope are not in the token; the server looks them up, so a change takes effect at once.

Working proposals for lifetimes (settings, not frozen): access token 15 minutes; refresh token 7 days, replaced at every use, with an absolute maximum of 30 days; after 5 failed logins in 15 minutes, further attempts are refused for 15 minutes (counted in cache; failed_login_count records it).

Refresh token handling: stored only as a hash; rotated at each use; a reused old token revokes the whole token family (TokenReuseDetected). On the web the refresh token travels in an HttpOnly, Secure, SameSite cookie, so scripts cannot read it. Passwords use Argon2id, a slow salted hash. PBKDF2 (the ASP.NET Core hasher) is kept only for compatibility: an old PBKDF2 hash is accepted at login and replaced by an Argon2id hash at the next successful login.

3.3 Session Validation and Revocation

- Every request checks that the session in the token is not revoked. The check uses a Redis set of revoked session keys that lives only as long as an access token; if Redis is unavailable the check falls back to the database.
- These events revoke all of a user's sessions in the same transaction as the change: role change, lock, exit, password change, administrator revoke. Logout revokes one session.
- A suspended tenant blocks the next token refresh and, through a tenant flag in the same cache, blocks existing access tokens. After a subscription expires the same flag carries the tenant's access mode (Full, Grace, ReadOnly or Blocked): in ReadOnly only reads are allowed, and Blocked acts like a suspension.

3.4 Authorization (RBAC)

Every request passes five checks, in this order.

| # | Check | Source of the rule |
| 1 | Authenticated, session valid | JWT and user_sessions |
| 2 | Role allows the action on the module | system_roles.permissions (View, Create, Edit, Approve, Cancel, Export, Override) |
| 3 | Scope allows the data | Branch scope; floor scope from staff_floor_scopes |
| 4 | Business authority | Override matrix (PRD M1.2) and Appendix N column Approval required; the approver is never the requester |
| 5 | The record is in a state that allows the action | Domain state machines (PRD C2) |

- Policies are named module.action, for example fees.approve-discount, so a permission is easy to find in code and in the role matrix.
- Owner-only actions (discount approval, penalty waiver, capacity override, period reopen, restore, staff unlock) are fixed in code. A custom role can never be given them.
- Role permissions are cached with the role's version; a change clears the cache and revokes the affected users' sessions.
- Super Admin roles never carry accounting, ledger, discount or refund permissions (PRD C2).

3.5 Tenant Isolation

1. The tenant is read from the token only.
2. When a transaction starts, the server runs SET LOCAL app.tenant_id = <tenant>; the row-level-security policies of the DDS use that value. SET LOCAL ends with the transaction, so pooled connections never leak a tenant.
3. Database roles: the application role has no DELETE, no superuser and no BYPASSRLS; migrations use a separate role that is used only by the deployment pipeline.
4. Platform users run with no tenant set, so they see no tenant rows (only tenants, plans and platform tables) unless a support grant exists (3.6).
5. Caches, file paths and log lines always include the tenant id; a cache key without one is a defect.
6. Background jobs run one tenant at a time and set the tenant the same way.
7. Reports and materialized views always filter by tenant in a shared query helper that cannot be skipped (NFR-TEN-03).
8. Automated tests on every release try to read and write across tenants and must fail to do so (NFR-TEN-02).

3.6 Support Access

| Mode | How access is granted | What the Super Admin sees |
| MASKED (default) | No request needed | Counts, statuses and summaries; mobile numbers and document references masked |
| FULL | A request with a mandatory reason; granted at once and logged | Full diagnostic data, read-only |
| APPROVAL | A request with a reason; the tenant's Owner or authorized user approves | Full data after approval, read-only |

1. The request creates a support_access_requests row before any data opens.
2. A grant has an end time (working proposal: 4 hours, at most 8), taken from the requested duration when the grant starts; it stops working by itself, and the requester, the Owner or a platform administrator can close it earlier. An APPROVAL request that is not answered by its deadline expires.
3. While a grant is active the server sets the tenant context to the granted tenant for that Super Admin only, with read-only permission.
4. Every call during the grant writes an audit row (event SupportDataAccessed) with audit_scope = SupportAccess; these rows are invisible to the tenant.
5. Masking is applied when data is converted to a response, so no screen can forget it.

3.7 Other Protections

- HTTPS everywhere with HSTS; a CORS allow-list of the front-end addresses only; standard security headers.
- Rate limiting per user and per address on login, refresh and password endpoints.
- Every input validated (FluentValidation) before it reaches a handler; database access only through parameters, never built strings.
- Secrets (database passwords, signing keys, gateway keys) live in a secrets store, never in code or logs, and are rotated on a schedule (NFR-SEC-07).
- Files are never public: downloads use short-lived signed links after a tenant and permission check; stored paths start with the tenant id.
- Dependencies are scanned for known vulnerabilities in the build pipeline.

---

4. Data Access Architecture

4.1 Persistence Approach

- EF Core with one database context whose mapping files are grouped by module; names follow the DDS (snake_case, plural). PostgreSQL enums map to the Appendix K enums.
- No lazy loading. What a query needs is loaded explicitly.
- Migrations are code-first, but they also carry hand-written SQL for what EF cannot express: row-level security policies, triggers (row version, immutability, tenant and branch checks, balanced vouchers), partial unique indexes and exclusion constraints.

4.2 Repositories

- One repository per aggregate root; the interface is defined in Application, the implementation in Persistence.
- A repository returns domain objects and never exposes a raw query handle to upper layers.
- Reads for screens and reports do not go through repositories. They use separate read queries that return flat result objects, which keeps the write model clean.

| Aggregate root | Contains |
| Admission | Its bed link, token and shift history |
| Customer | Guardians, consents |
| Bed (in Property) | Its state and occupant |
| Voucher | Its voucher entries |
| FeeInstallment | Its discount and waiver records |
| SecurityDeposit | Its settlement figures |
| PdcRegister entry | Its replacement chain |
| StockItem | Its stock transactions |
| Lead | Its follow-ups |
| User | Its sessions |

4.3 Unit of Work and Transactions

One command handler runs in one transaction, wrapped by a common pipeline step:

1. Begin the transaction and set the tenant context (3.5).
2. Run the handler, which changes domain objects.
3. Save: the interceptors add audit rows, stamp created_by and updated_by, and write the events to the outbox (Part 5).
4. Commit. On failure everything rolls back, including audit rows and events.

Rules:

- No call to an outside service (SMS, WhatsApp, email, storage) happens inside the transaction; the outbox carries that work out after commit.
- A voucher and the business record that caused it (installment, deposit, PDC) are saved in the same transaction.
- Reading is done in the same transaction only when it must be consistent with the write; other reads use short, separate transactions.
- Default isolation is Read Committed. Places that need stronger protection use row locks (4.5).

4.4 Row-Level Security in Practice

- The tenant setting is applied by a connection and transaction hook in Persistence, not by each query.
- A request without a tenant (platform user) gets only the platform tables.
- Integration tests run against a real PostgreSQL with RLS on, using an application role that cannot bypass it, so a missing policy shows up as a failing test.

4.5 Concurrency

| Situation | Mechanism |
| Two people edit the same record | Optimistic check on row_version; the second save gets HTTP 409 and the user reloads |
| Two operators book the same bed | Same check, which gives first-save-wins (PRD M2.3); the second is told the bed is locked |
| Next customer code, voucher number, lead number, employee code | A counter row locked with SELECT ... FOR UPDATE inside the transaction, so numbers are never duplicated and customer codes are never reused |
| Stock quantity | The stock item row is locked while the transaction is applied; a result below zero is refused |
| Deposit settlement | The deposit row is locked until the refund voucher is posted |
| Payment or voucher request repeated by a slow network | An idempotency key stored with the first result; a repeat returns that result instead of posting twice |

When several rows are locked, they are always locked in the same order (by table, then id) to avoid deadlocks. Background jobs retry on a conflict; people are asked to retry.

4.6 Read Models and Reports

- Dashboards read the materialized views (mv_dashboard_occupancy, mv_meal_counts, mv_outstanding_fees, mv_daily_revenue), refreshed concurrently by a background job.
- Every list is paged with a maximum page size; search uses the indexes of the DDS.
- Exports run as background jobs for large data and are delivered as a file link.

4.7 Migrations, Seeding and Provisioning

- Migrations run from the deployment pipeline with the migration role, before the new application version starts. Changes follow expand-then-contract, so the old and the new version both work during a rolling deployment.
- Built-in data (enum-dependent defaults, built-in roles, system account heads such as the Security Deposit liability) is created by migrations.
- Creating a tenant runs one provisioning routine in one transaction: tenant, default branch and branch_settings, copies of the built-in roles, default chart of accounts with the built-in system ledgers (DDS 7.1.21), the Owner user, and the first academic session.

4.8 Time and Money

- All times are stored in UTC through an injected clock. Business dates (attendance date, meal date, voucher date) are derived from the branch's time zone in branch_settings.
- Money is a decimal type with two places and is never a floating-point number. Amounts are rounded to the paisa once, at the posting boundary, and the rule is the same in every module.

---

5. Cross-Cutting Concerns

5.1 Audit

- Audit rules come from Appendix N. They are kept in one table in code (event, audit mode, reason required, approval required, retention category, basis) and a test fails if it differs from Appendix N.
- Every command that raises an audited event writes its audit_logs row through one audit interface, in the same transaction as the change (NFR-AUD-02). A change without its audit row cannot be saved.
- If the matrix says a reason is required, the command is refused without one before anything is saved.
- Conditional events are audited when the tenant's audit policy turns them on; the default is on (Appendix N). The policy is stored per tenant (table `tenant_settings`, DDS 7.1.19).
- Each audit row gets its audit_scope (Tenant, Platform, SupportAccess, System) and its retention category at write time.
- The audit table is append-only at the database level (DDS 5.1). Viewing the audit dashboard is not audited; exporting it is.

5.2 Events

- Business events are raised inside the Domain layer with the names of Appendix M. A test fails if a raised name is not in the catalogue.
- Every event travels in one envelope: event id, name, version, tenant, branch, actor, time, entity type and id, and a small payload.
- Two kinds of handlers:

| Kind | Runs | Examples |
| In the transaction | Before commit, same transaction | Audit row, bed state change, voucher posting, meal exclusion on leave |
| After commit | Later, from the outbox | Notifications, analytics updates, usage metrics, parent alerts |

- Outbox: events for after-commit handlers are saved in an outbox table in the same transaction. A dispatcher job reads unprocessed rows (using row locks that skip rows other workers hold), runs the handlers and marks them done. Delivery is at-least-once, so every handler is safe to run twice (it checks the event id).
- A failing handler is retried with growing delays; after a set number of attempts the event is flagged and raised on the monitoring alert, never silently dropped.

5.3 Notifications

1. A domain event (for example LeaveOverdue or PdcBounced) reaches the Notifications module through the outbox.
2. The module picks the template and the recipients (the primary guardian, staff, the Owner), and creates a notifications row with status Queued.
3. A channel adapter sends it by SMS, WhatsApp Business API, email or in-app message. Each channel is behind one interface, so a provider can be replaced without touching business code.
4. The provider's reply or webhook moves the status to Sent, Delivered, Read or Failed; a failure keeps its reason.
5. Failed sends are retried with growing delays up to a fixed number of attempts.

Messages that are operational (fees due, leave alerts, late return) go to guardians without marketing consent. CRM and referral messages are sent only to people with an Active consent of the right type (PRD E8).

5.4 Logging

- Serilog writes structured logs. Every line has a correlation id, tenant id, user id, route and duration, so one request can be followed across the API and worker.
- Logs never contain passwords, tokens, full mobile numbers, document contents or health notes. Request and response bodies are not logged by default.
- Logs are technical records for the developers and support; the audit log is the business record. They are kept separate and have separate retention.
- An error response to the user carries the correlation id so support can find the exact failure.

5.5 Caching

Redis holds only data that is safe to be a few seconds old, and every key starts with the tenant id.

| What | Lifetime | Cleared when |
| Revoked session keys | As long as an access token lives | Expires by itself |
| Role permissions | Until the role changes | The role's version changes |
| Tenant status and subscription validity | About one minute | Tenant or subscription changes |
| Branch settings | A few minutes | Settings are saved |
| Login rate-limit counters | Window length | Expires by itself |

Never cached: bed states and the live bed map, balances, ledger totals, stock quantities, deposit figures, anything a person must see exactly as saved. If Redis is down the system falls back to the database and stays correct, only slower.

5.6 Background Jobs

Jobs run in a separate worker program built from the same code, implemented as hosted services. Each job is safe to run twice, runs for one tenant or branch at a time with the tenant context set, and uses the branch's time zone. A PostgreSQL advisory lock makes sure two workers never run the same job at once.

| Job | When | Purpose |
| Outbox dispatcher | Every few seconds | Delivers after-commit events (5.2) |
| Notification retry | Every minute | Retries failed sends |
| Meal eligibility generation | Daily, per branch | Builds upcoming meal_eligibility rows from customer_meal_plans |
| Kitchen cut-off processing | At each branch cut-off time | Closes the slot, marks missed meals |
| Overdue leave check | Every few minutes | Moves leaves to Overdue and alerts parents |
| Visitor overstay check | Every few minutes | Raises overstay alerts |
| Overdue installment check | Daily | Moves installments to Overdue |
| Token expiry check | Daily | Raises TokenExpired and reminds parents |
| Document expiry check | Daily | Moves documents to ExpiringSoon or Expired and notifies |
| Staff absence check | Daily | Owner alert for non-login staff; auto-lock for login staff after N days |
| Subscription expiry check | Daily | Expires subscriptions and raises warnings |
| Analytics view refresh | Working proposal: every 15 minutes | Refreshes the materialized views concurrently |
| Usage metrics roll-up | Daily | Builds data for the tenant health score |
| Session clean-up | Daily | Removes old expired sessions |
| Scheduled backup | Per backup plan (6.5) | Starts the daily backup and checks the result |
| Ration cost posting | Daily, after the kitchen day closes | Posts one cost journal per branch from the day's stock issues and consumptions at weighted average cost (Open Item #15) |

Every run is logged with its result, and a failed run raises an alert.

5.7 Other Shared Behaviour

- Response and errors: every response uses { success, message, data } (PRD C5). Errors add an error code and the correlation id. HTTP codes: 400 invalid input, 401 not signed in, 403 not allowed, 404 not found, 409 conflict (changed by someone else), 422 business rule broken.
- Module gate: a request for a module hidden by the tenant's business mode or plan (PRD D1) is refused by one gate in the API pipeline.
- Versioning: endpoints start with /api/v1.
- Uploads: file type and size limits, a malware scan before a file becomes available, and storage in the tenant's path.
- Validation: every command has a validator; rules shared with the Domain are written once.

---

6. Deployment Architecture

6.1 Environments

|  | Development | Staging | Production |
| Purpose | Building and testing a change | Proving a release before it goes live; acceptance testing, load tests, restore drills | Real use |
| Data | Synthetic seed data only | Synthetic or anonymised data only; never real student data | Real data |
| Infrastructure | Developer machine with containers for PostgreSQL and Redis; storage emulator | Same kinds of services as production at smaller size | Managed, highly available services |
| Notifications | A fake gateway that only logs messages | Gateway sandbox accounts | Live gateways |
| Deployed by | The developer | The pipeline, automatically after tests pass | The pipeline, after a person approves |
| Access | Developers | Developers and testers | Named administrators only, with audit |

6.2 Runtime Components

| Component | Notes |
| Front-end application | Served through a CDN |
| API application | At least two instances behind a load balancer, so one can be updated or fail without downtime |
| Worker application | Runs the jobs of 5.6; a second copy waits as standby and takes over through the job lock |
| PostgreSQL | Managed service with automatic backups and point-in-time recovery; a standby copy is added when capacity validation (#12) requires it |
| Redis | Managed service |
| Object storage | Private buckets, versioning on |
| Secrets store | Holds all keys and passwords |
| Logs, metrics and alerts | One central place for API, worker and database |
| Edge protection | HTTPS termination, web application firewall and rate limits at the entry point |

6.3 Configuration and Secrets

- Settings differ per environment and live outside the code. Secrets come only from the secrets store, never from the repository or the pipeline logs.
- Switches for new features can be turned on per environment without a new release.

6.4 Build and Release Pipeline

Every change goes through a pull request and the same pipeline:

1. Build.
2. Unit tests (Domain and Application).
3. Integration tests on a real PostgreSQL with row-level security on, including the cross-tenant tests.
4. Architecture tests (module boundaries, layer dependencies).
5. Security checks: vulnerable dependencies and leaked secrets.
6. Package and deploy to staging; run migrations; run smoke tests.
7. A person approves the release.
8. Production: migrations first, then a rolling update of the API and worker; then post-release checks.
9. If a check fails, the previous version is restored; migrations are written so the previous version still works with the new database (expand-then-contract).

6.5 Backup and Recovery

- Daily scheduled backup and a backup before every major import (PRD D9); point-in-time recovery for the database; versioning on the document storage.
- A test restore of each period's backup is run and recorded (NFR-BCK-03), and a recovery drill is held before commercial launch.
- Working targets: RPO 24 hours, RTO 8 hours (Open Item #12).
- Two kinds of restore exist and must not be confused: a platform restore of the whole database after a disaster (platform administrators), and an Owner restore of one tenant's data (PRD D9: Owner only, with a reason, an audit entry and a logged restore point). Phase 1 for the Owner restore: the Owner sends a restore request with a reason and the platform team performs the restore, with an audit entry and a logged restore point. Phase 2, only if a real need is shown: a tenant-scoped restore. An Owner-driven restore inside the shared database is not built.

6.6 Monitoring and Operations

- Health checks for liveness and readiness of API, worker, database, Redis and storage.
- Measures with alerts: response time against the 2-second target, error rate, outbox backlog, failed jobs, database connections, free disk, certificate and subscription expiry, backup success.
- Written runbooks for the common incidents and a simple incident record.
- Availability is measured monthly against the 99.5% working target.

6.7 Hosting and Data Protection

- The cloud provider (Azure or AWS, PRD I3) is not yet chosen. Every component above exists on both; the choice depends on cost, an Indian data region and the team's skills.
- Data is encrypted in transit and at rest. Production data is never copied to development or staging.
- Starting size for the pilot is small (two API instances, one worker, one database); real sizing waits for the load test (#12).

---

7. Decisions, Additions to the DDS and Requirement Traceability

7.1 Decisions to Confirm

| # | Decision | Outcome | Status |
| A1 | Application style | Modular monolith (Part 2) | Proposed |
| A2 | Use-case dispatch | One handler per use case; a mediator library is optional and chosen at build time | Proposed |
| A3 | Password hash | Argon2id; PBKDF2 kept only for compatibility | Decided |
| A4 | Refresh token on the web | HttpOnly cookie | Proposed |
| A5 | Token lifetimes and failed-login rule | Access 15 minutes, refresh 7 days (30 days maximum), 5 failures in 15 minutes then a 15-minute pause | Decided |
| A6 | Support grant length | 4 hours, read-only | Working proposal, stays open |
| A7 | Background jobs | Hosted services in the worker now; Hangfire later if the product outgrows them | Decided |
| A8 | Cloud provider | Azure or AWS | Open, business decision |
| A9 | Notification providers | One SMS provider, WhatsApp Business API, one email service; platform-wide credentials at first | Proposed |
| A10 | Audit and outbox | Audit in the transaction; other handlers through the outbox | Proposed |
| A11 | Owner restore | Phase 1: Owner requests, platform team restores. Phase 2: tenant-scoped restore only if a real need is shown. No Owner-driven restore in the shared database | Decided |
| A12 | Mobile | Responsive web first; native apps later | Proposed |
| A13 | Four architecture tables | outbox_messages, number_sequences, idempotency_keys, tenant_settings become DDS v1.0 core tables | Decided |

On freezing, the proposals A1, A2, A4, A9, A10 and A12 stand as written. Amendment 1 (December 2026) to the PRD appendices and the DDS closed six gaps found while writing the API Specification; the architecture is unchanged. The accounting recognition policy (Open Item #13) is a chartered accountant's decision that must be taken before the accounting build; it changes which ledgers are posted, not how the application is structured.

Amendment 2 (December 2026) added the audit event for every read under a support grant, the requested-duration and approval-deadline columns for support requests, and the subscription grace and read-only periods. AAS 3.3 and 3.6 are updated to match; nothing else in the architecture changes. The number of grace and read-only days is Open Item #14, a business decision.

Amendment 4 (December 2026) adds the daily ration-cost posting job to the job list of 5.6 and the inventory system ledgers to the provisioning of 4.7 (DDS 7.1.21). The costing method itself is Open Item #15.

7.2 DDS v1.0 Core Tables Added for the Architecture (Approved)

The architecture needs four tables that the first DDS draft did not have. They are approved and are now part of the DDS v1.0 core tables (DDS 7.1.16 to 7.1.19). The summary below is kept for reference.

| Table | Purpose | Main columns |
| outbox_messages | Events waiting for after-commit handlers (5.2) | tenant_id (nullable), event_name, event_version, payload (jsonb), occurred_at, processed_at, attempt_count, next_attempt_at, last_error; partial index on unprocessed rows |
| number_sequences | Safe next number for customer codes, voucher numbers, lead numbers and employee codes (4.5) | tenant_id, branch_id (nullable), sequence_type (sequence_type_enum), last_value; unique per tenant, branch and type |
| idempotency_keys | Repeat-safe payment and voucher requests (4.5) | tenant_id, user_id, key, request_hash, response_status, response_body, expires_at; unique on tenant and key |
| tenant_settings | Tenant-wide settings: the audit policy for Conditional events and other tenant options (5.1) | tenant_id (unique), audit_policy (jsonb), extra_settings (jsonb) |

7.3 Requirement Traceability

| Requirement | Where it is met |
| NFR-SEC-01, 02, 03 (authentication, RBAC, tenant context) | 3.2, 3.4 |
| NFR-SEC-04 (exit and lock end sessions at once) | 3.3 |
| NFR-SEC-05 (masking) | 3.6 |
| NFR-SEC-06, 07 (documents, secrets) | 3.7, 6.3 |
| NFR-TEN-01 to 05 (isolation) | 3.5, 4.4 |
| NFR-DAT-01 to 04 (no hard delete, balanced vouchers, locks, unique constraints) | DDS, 4.1, 4.3 |
| NFR-DAT-05 (no silent overwrite) | 4.5 |
| NFR-AUD-01 to 04 (append-only, same transaction, content, isolation) | 5.1, DDS 5.1 |
| NFR-BCK-01 to 04 (backups, restore, validation, visibility) | 5.6, 6.5, 6.6 |
| NFR-BCK-05 (manual attendance in outages) | Attendance module with manual source; offline sync in the API Specification |
| NFR-CMP-01, 03 (export, dry-run import) | 4.6, API Specification |
| NFR-USE-01 to 03 (devices, clicks, one notification engine) | 1.4, 5.3 |
| Capacity targets (O3) | 6.2, 6.6, validated under #12 |

7.4 What Comes Next

- API Specification: one endpoint list per module of 2.2, with the policy names of 3.4, the response format and error codes of 5.7, and the plural paths of Appendix L.
- Implementation Plan: the sprint plan of PRD D4 mapped onto the modules, starting with Identity and Access, Property and the shared pipeline, then Admissions, Attendance and Gate, Meals and Delivery, and Fees and Deposits for the pilot MVP.
