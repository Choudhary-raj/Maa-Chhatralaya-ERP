Implementation Plan v1.0: Pilot MVP

Maa Chhatralaya Management Software. This plan turns the frozen specifications into an order of work for the pilot at Maa Chhatralaya. It adds no features. Status: draft for review.

| Item | Value |
| Based on | PRD v1.0 with Appendices K to O, DDS v1.0 (Amendments 1 to 4), AAS v1.0, API Specification (Sections 1 to 9, 13, 14, 16 written) |
| Pilot site | Maa Chhatralaya: one branch, about 100 to 108 students, 3 floors, 6 flats, 24 rooms |
| Pilot scope | PRD Sprints 1, 2, 3, 4, 5 and 7, with the minimal Accounting foundation (API Part 6.2) |
| Durations | Not set here. They are set after Sprint 0 shows how fast the team really works |

Contents

1. Readiness Verdict
2. Working Rules
3. Pilot Scope
4. Sprint Plan
5. Dependencies Found While Planning
6. Decisions Needed, and When
7. Risks
8. Definition of Ready and Definition of Done
9. Specification Still To Write, Just in Time
10. First Actions
11. Sprint 0 Backlog

---

1. Readiness Verdict

Question: if development started tomorrow, is there enough documentation? Answer: yes, for the pilot. What is still missing is small and can be written just before the sprint that needs it.

| Area | State |
| Product (PRD v1.0 and Appendices K to O) | Frozen and complete |
| Database (DDS v1.0) | Frozen, with Amendments 1 to 4 applied; 35 enums, all tables for the pilot specified |
| Architecture (AAS v1.0) | Frozen; open items are business decisions only |
| API contract | Pilot sections written: 1 rules, 2 authentication, 3 admissions, 4 property, 5 attendance and leave, 6 meals, 7 fees, 8 minimal accounting, 9 users and roles, 16 errors. Two small pieces are missing and are listed in Part 9 |

Recommendation: stop writing new specification beyond what the next sprint needs, and stop creating new documents. From here the specification is written just in time, one sprint ahead, and any gap it reveals goes through the same amendment record as before.

The sections left unwritten (CRM, workflow, the full notification engine, the full system section, offline sync, subscriptions billing screens, staff screens) are not needed for the pilot.

---

2. Working Rules

1. Specification before code. A story starts only when the endpoint, table, enum and event it uses are in the documents (Definition of Ready, Part 8).
2. No silent deviation. If the code needs something the documents do not say, the work stops and the change is recorded as an amendment, then built.
3. Tenant isolation is tested from the first sprint. The pipeline fails a build in which one tenant can read or write another's data (NFR-TEN-02).
4. Names come from the documents. Enum values from Appendix K, events from Appendix M, error codes from API Section 16, table and column names from the DDS.
5. One module owns its tables. Architecture tests fail the build when a module touches another module's tables (AAS 2.3).
6. Keep the repository in step with the documents. Put the frozen documents in the repository's documentation folder and have AI_CONTEXT.md point the coding assistants to them. At the end of each sprint update PROJECT_STATUS.md, SPRINT_HISTORY.md, DECISIONS_LOG.md and TECHNICAL_DEBT.md, which the repository already has.
7. Small, reviewed changes. Every change is a pull request that passes the pipeline of AAS 6.4 before it merges.

---

3. Pilot Scope

| In the pilot | Not in the pilot (later) |
| Login, roles, users, sessions, audit (PRD Sprint 1) | CRM, waiting list, forecast |
| Property and the live 5-colour bed map (Sprint 2) | Visitors, incidents, maintenance tickets |
| Admissions, customers, guardians, documents, token, check-in and check-out (Sprint 3) | Delivery runner app and containers (Sprint 6) |
| Attendance, gate pass and leave, with parent alerts (Sprint 4) | Inventory, vendors, stock (Sprint 9) |
| Meal plans, headcount, leave-based meal exclusion, extra plate (Sprint 5) | Staff screens, handovers, auto-lock (after the pilot) |
| Fees, installments, discounts, deposit settlement and cheques (PDC Lite) (Sprint 7) | Full accounting reports (Sprint 8, trial balance and profit and loss) |
| Minimal accounting foundation: ledgers, vouchers, receipts, journals, period locks | Subscriptions billing, support access screens, offline sync |

The pilot runs one tenant and one branch, provisioned by the platform team with the provisioning routine (API 13.2), so no tenant-management screens are needed yet.

---

4. Sprint Plan

Sprint numbers are those of PRD D4. Sprint 0 and Sprint P are added.

| Sprint | Goal | Builds | Needs first |
| 0 | A working environment and pipeline | Environments, repository layout, pipeline with tenant-isolation and architecture tests, secrets, database baseline | Nothing; the cloud choice is needed only to provision staging |
| 1 | Foundation | Identity and Access, tenant provisioning, RBAC, audit, sessions, sequences, outbox, idempotency, academic sessions | Sprint 0 |
| 2 | Property and the accounting foundation | Property and live bed map; minimal Accounting in a second track | Sprint 1 |
| 3 | Admissions | Customers, guardians, documents, admissions, token, check-in, check-out | Sprints 1 and 2 |
| 4 | Attendance and leave | Attendance, leave and gate pass, parent alerts through a basic sender | Sprint 3 |
| 5 | Meals | Meal plans, eligibility, headcount, extra plate, leave integration | Sprints 3 and 4 |
| 7 | Fees and deposits | Installments, payments, discounts, waivers, deposit settlement, receipts | Sprints 2, 3, decision #13 |
| P | Pilot hardening | Acceptance testing at the site, load test, backup and restore drill, opening-balance import | Sprint 7 |

Sprint 0: Environment and Pipeline

- Development and staging environments (AAS 6.1), secrets store, database and Redis.
- Pipeline steps of AAS 6.4: build, unit tests, integration tests on real PostgreSQL with row-level security, architecture tests, security scan.
- Database baseline from DDS Section 1: standard columns, naming, enums, the application and migration roles.
- Exit check: a trivial change goes from pull request to staging through the pipeline, and a deliberately broken tenant-isolation test fails the build.

Sprint 1: Foundation (PRD Sprint 1)

- First story: compare the existing .NET solution with the documents. The repository already has JWT sign-in, Swagger, Serilog, FluentValidation and EF Core migrations. List what differs from AAS 3 (refresh-token rotation, user_sessions, tenant claim, row-level-security context) and DDS Section 1, and fix the differences before adding features.
- Tables: tenants, branches, branch_settings, tenant_settings, users, system_roles, user_sessions, password_reset_tokens, audit_logs, number_sequences, outbox_messages, idempotency_keys, academic_sessions, tenant_subscriptions and subscription_plans (provisioning only).
- API: Section 2 (authentication), Section 9.1 to 9.3 (users, roles), Section 13.2 (provisioning only), Section 3.3 (academic sessions), the shared rules of Section 1.
- Shared services: audit writer, outbox and dispatcher, idempotency, tenant context, permission policies, error handling.
- Exit check: an Owner signs in, creates a Warden user, the audit log shows it, a second test tenant cannot see the first tenant's users, and a revoked session stops working at once.

Sprint 2: Property and the Accounting Foundation (PRD Sprint 2)

- Track A, Property: buildings, floors, flats, rooms, beds; API Section 4 (branches, hierarchy, structure generator, beds, live map); gender lock, capacity check, first-save-wins.
- Track B, minimal Accounting: account_heads, ledgers, vouchers, voucher_entries, period_locks; the built-in system ledgers (DDS 7.1.21) created by provisioning; the internal posting interface; API Section 8.3. It is pulled forward from Sprint 7 because the admission token in Sprint 3 posts a receipt (Part 5).
- Exit check: the Maa Chhatralaya building is created with the generator (24 rooms and their beds), the live map shows it, and a manual receipt voucher posts and balances.

Sprint 3: Admissions (PRD Sprint 3)

- Tables: customers, guardians, admissions, consents, document_vault, bed_shift_history.
- API: Section 3.2, 3.4 and 3.5 (customers, guardians, admissions, consents, documents).
- Token posts a receipt through Accounting and reserves a bed; check-in turns it Red; shift-bed writes history; check-out moves the bed to inspection. Check-out checks fees and deposit through ports that report nothing owing until Sprint 7 connects them.
- Exit check: a student goes from admission form to token, confirmation and check-in, the bed map changes colour at each step, and every step has its audit entry.

Sprint 4: Attendance and Leave (PRD Sprint 4)

- Tables: attendance_logs, leave_requests, notifications.
- API: Section 5.2 and 5.3; a minimal sender behind the notification interface (AAS 5.3) so the parent alerts for out, in, late and leave can be sent.
- Leave endpoints call the Meals module through a port that does nothing until Sprint 5.
- Exit check: a parent request is approved, the student is marked out and back, the parent receives each alert, and an overdue leave is detected by the job.

Sprint 5: Meals (PRD Sprint 5)

- Tables: meal_plans, meal_plan_slots, customer_meal_plans, meal_eligibility.
- API: Section 6.2 and 6.3; the daily generation job and the kitchen cut-off job; the leave integration of Sprint 4 is switched on.
- Exit check: Full Day Meal (PRD Amendment 5) gives four meals a day, a leave removes meals, an early return restores them, and a return after the cut-off needs an extra plate.

Sprint 7: Fees and Deposits (PRD Sprint 7)

- Tables: fee_installments, discount_requests, penalty_waivers, security_deposits, and pdc_register (PDC Lite, described below).
- API: Section 7; the postings of API 8.1 become live; check-in and check-out of Sprint 3 now enforce dues and deposit.
- Exit check: an annual fee with three installments is generated, a payment posts a receipt, a discount needs the Owner, and a deposit is collected and settled at check-out with the refund formula right to the rupee.

PDC Lite (decided). The pilot site pays by cheque, so Sprint 7 includes a basic cheque register. In: receive a cheque, deposit it, clear it (posts the receipt and applies it to the installment), bounce it (keeps the original, posts the penalty, returns the installment to Overdue), link a replacement to its parent as a cheque or as cash, and list and filter cheques. Left for later: a clearance-queue dashboard, reminders before cheque dates, entering a whole cheque schedule at once, and bank reconciliation. The PRD placed cheques in Sprint 8; this moves the basic register earlier.

Sprint P: Pilot Hardening

- Acceptance testing by the Owner, Warden, Accountant, Kitchen Incharge and parents on desktop and mobile.
- Load test at the working targets (O3) and recording of real measurements for Open Item #12.
- Backup and restore drill (NFR-BCK-03), opening-balance and student import with dry run, penetration check of tenant isolation.
- Exit check: zero critical or high defects, a recorded restore, and the Owner's written go-live approval.

---

5. Dependencies Found While Planning

| Finding | Effect on the plan |
| The admission token posts a receipt voucher (API 3.4), but Accounting is in Sprint 8 of the PRD plan | The minimal Accounting foundation is built in Sprint 2, in parallel with Property, not in Sprint 7 |
| Token and deposit postings do not depend on the accrual or cash policy, but installment and payment postings do (Open Item #13) | Sprint 2 can proceed; decision #13 is needed before Sprint 7 starts |
| Check-out needs the deposit and the dues, which Fees builds in Sprint 7 | Sprint 3 uses ports that report nothing owing; Sprint 7 connects them and the rule becomes strict |
| Leave excludes meals, and Meals is built after Leave | Sprint 4 builds leave with an empty meals port; Sprint 5 connects it |
| Parent alerts need a notification sender, but the full notification engine is a later sprint | Sprint 4 builds only the sender and the notifications table (Part 9) |
| Maa Chhatralaya's fee model is an annual package with a three-installment cheque schedule | Decided: PDC Lite is built in Sprint 7 |

---

6. Decisions Needed, and When

| Decision | Needed before | Why |
| A8 Cloud provider (Azure is the working choice; the Owner confirms) | End of Sprint 0 | Local development does not need it; provisioning staging does. Everything is built provider-neutral until then (Part 11.4) |
| A9 SMS, WhatsApp and email providers | Start of Sprint 4 | Parent alerts; WhatsApp Business approval takes time, so apply early |
| #13 Accounting recognition policy (chartered accountant) | Start of Sprint 7 | Decides the ledgers of installment and payment postings |
| Cheques in the pilot (decided: PDC Lite in Sprint 7) | Planning of Sprint 7 | The pilot site's fee model uses a cheque schedule; PRD puts cheques in Sprint 8. Decided: PDC Lite is built in Sprint 7 (Part 4); the advanced lifecycle comes later |
| Interface languages (NFR-USE-04) | Start of Sprint 3 | Admission and parent screens |
| A6 Support grant length | Before the first support access | Not needed for the pilot |
| #14 Grace and read-only days | Before the first tenant on a paid plan | Not needed for the pilot |
| #10 Audit retention, #12 Capacity targets | Before commercial launch | #12 is measured in Sprint P |
| #15 Inventory costing | Before inventory is built | Not in the pilot |

---

7. Risks

| Risk | Effect | Mitigation |
| A defect lets one tenant see another's data | The most serious failure for a SaaS | Row-level security forced on, isolation tests in every build, a manual check in Sprint P |
| Decision #13 comes late | Fees cannot be finished | Meet the chartered accountant during Sprint 1 with the posting table of API 8.1 |
| Existing code differs from the documents | Rework | The first Sprint 1 story compares them and fixes the differences first |
| New gaps keep appearing as sections are written | Documents run ahead of the code | Write only one sprint ahead; keep the amendment record; stop writing sections not needed by the pilot |
| WhatsApp or SMS provider approval is slow | Parent alerts delayed | Apply in Sprint 0; start with SMS if needed |
| Coding assistants produce code that ignores the rules | Hidden defects | Pipeline tests, architecture tests, a review checklist built from Part 8 |
| Real data has to come from existing records | Go-live delayed | A scripted import with dry run in Sprint P; clean the source data in advance |
| Capacity is unknown (#12) | Surprises at go-live | Measure in Sprint P, with the partition-ready tables of DDS 7.3 |

---

8. Definition of Ready and Definition of Done

A story is ready when:

1. Its endpoint is written in the API Specification, with policy, request, response, rules, events, audit and transaction class.
2. The tables and enums it uses are in the DDS and Appendix K, and its events are in Appendix M and N.
3. Its error codes are in Section 16.
4. Any open decision that touches it is closed.
5. Its test cases are listed, including a tenant-isolation case and a permission case.

A story is done when:

1. The endpoint matches the specification and passes contract checks.
2. The migration is applied with its indexes, constraints and row-level security.
3. Permissions are enforced on the server, not only in the screen.
4. The audit entry and events appear exactly as the matrices say.
5. Unit, integration, isolation and architecture tests pass in the pipeline.
6. The screen works on desktop and mobile where the role needs it (PRD D4).
7. The repository files of Working Rule 6 are updated.

A sprint is done when its exit check passes, there are no critical or high defects, and the Owner has accepted the demonstration.

---

9. Specification Still To Write, Just in Time

| Piece | Needed by | Content |
| API Section 15, pilot subset | Sprint 1 and 2 | Audit-log read, tenant settings (audit policy), global search, health check |
| API Section 12, minimal | Sprint 4 | The notification sender: templates, channels, delivery status callback, retry |
| Amendment for Sections 12 and 15 gaps | Before those sprints | Whatever the two pieces above reveal |
| API Sections 6.4 to 6.6, 10, 11, 17 and the rest of 15 | After the pilot | Not needed for go-live |
| Open amendments G-20, G-21 (staff leave dates, leave-end event) | Before the staff sprint | Not in the pilot |

---

10. First Actions

1. Confirm the cloud provider (A8). Azure is the working choice; it gates only the provisioning of staging.
2. Meet the chartered accountant about Open Item #13, with the posting table of API Section 8.1.
3. Put the frozen documents into the repository and update AI_CONTEXT.md to reference them.
4. Start the gap analysis of the existing .NET solution against AAS 3 and DDS Section 1.
5. Apply for the SMS and WhatsApp accounts (A9).
6. Cheque decision made: PDC Lite in Sprint 7.

---

11. Sprint 0 Backlog

Sprint 0 delivers no feature for users. It delivers a place to build in where the rules of the documents are already enforced by the machine, so later sprints cannot quietly break them. Durations are set after Sprint 0.

11.1 Target Repository Layout

| Folder | Holds |
| docs/master | The frozen documents exactly as approved: PRD, DDS, AAS, API Specification, Implementation Plan, exported as Markdown. They change only through a recorded amendment |
| docs/reference | Working papers: the gap analysis report (S0-10), decision records, glossary, meeting notes, old drafts |
| db/scripts | SQL that is not a migration: role creation, row-level-security templates, seed data, restore-drill scripts |
| src/ | The six projects of AAS 1.3: Api, Application, Domain, Infrastructure, Persistence, Shared |
| tests/ | Domain.Tests, Application.Tests, Persistence.IntegrationTests, Api.Tests, Architecture.Tests |
| Repository root | AI_CONTEXT.md, PROJECT_STATUS.md, SPRINT_HISTORY.md, DECISIONS_LOG.md, TECHNICAL_DEBT.md, DEPLOYMENT_GUIDE.md (already present) |

The exact folder names of the existing repository are mapped in S0-10; this layout is the target.

11.2 Stories

| ID | Story | Acceptance criteria |
| S0-01 | Repository layout and documents | The folders above exist. The frozen documents are in docs/master. AI_CONTEXT.md tells coding assistants to read them first and never to change a rule without an amendment. DECISIONS_LOG.md records the decisions made so far (A3, A5, A7, A11, PDC Lite, Azure as working choice) |
| S0-02 | Solution structure matches AAS 1.3 | The six projects reference each other only in the allowed direction (API to Application to Domain; Persistence and Infrastructure implement Application's interfaces). Test projects exist. The solution builds |
| S0-03 | One-command local environment | A single Docker Compose command starts PostgreSQL, Redis, a storage emulator, a fake notification gateway that only logs messages, and the API. A new developer follows DEPLOYMENT_GUIDE.md and has it running. Seed data creates one test tenant |
| S0-04 | Database baseline migration | Creates the extensions needed (btree_gist among them), the application role (no DELETE, no superuser, no BYPASSRLS) and the separate migration role, the 35 enum types of Appendix K, the row-version trigger, the append-only trigger function, the tenant-context setting app.tenant_id and a row-level-security policy template. Naming follows DDS 1.1 |
| S0-05 | Pipeline skeleton | On every pull request: build, unit tests, integration tests against a real PostgreSQL with row-level security on, architecture tests, a vulnerable-dependency scan, a leaked-secret scan, and a container build. A staging deploy job exists but is switched off until staging exists |
| S0-06 | Test harness | An isolation fixture creates two tenants; a sample test proves tenant B cannot read or write tenant A's rows and the pipeline fails when it can. Architecture tests check layer direction and module table ownership. A contract-test placeholder compares the generated OpenAPI document with the API Specification |
| S0-07 | API conventions skeleton | Base path /api/v1; the success and error envelopes of API 3.3 with the GEN- codes; a correlation id on every response; one exception-handling middleware; FluentValidation wired into the pipeline; Idempotency-Key and If-Match handling stubs; Swagger generated; live and ready health endpoints; Serilog writing the fields of AAS 5.4 and never passwords, tokens or full mobile numbers |
| S0-08 | Configuration and secrets | Settings differ per environment. No secret in the repository or in logs, proved by the secret scan. Local secrets come from the developer's user secrets; staging and production will read a secrets store |
| S0-09 | Provider-neutral foundations and staging plan | Storage, cache, secrets and notifications sit behind interfaces so no cloud-specific type leaks into the Domain or Application. The staging plan of 11.4 is written and costed for pilot size |
| S0-10 | Gap analysis of the existing code | The checklist of 11.3 is filled for the current solution. The report lists each difference, whether it is a fix, a rewrite or acceptable, and becomes the first backlog of Sprint 1 |

11.3 Gap Analysis Checklist (for S0-10)

Give this table and the repository to the coding assistant. It fills the third column from the code; a person reviews it.

| # | Check | Specification | Current code (to fill) | Action |
| 1 | Access token carries user, tenant, role, user type and session key | AAS 3.2 |  |  |
| 2 | Access token 15 minutes; refresh 7 days (30 at most), rotated on every use | AAS 3.2, A5 |  |  |
| 3 | Refresh token stored only as a hash in user_sessions; reuse revokes the family | DDS 7.1.12, AAS 3.3 |  |  |
| 4 | Session revocation checked on every request | AAS 3.3 |  |  |
| 5 | Passwords hashed with Argon2id (PBKDF2 only for compatibility) | AAS 3.2, A3 |  |  |
| 6 | Tenant read only from the token; SET LOCAL app.tenant_id at transaction start | AAS 3.5 |  |  |
| 7 | Row-level security enabled and forced; application role without DELETE and BYPASSRLS | DDS 1.6 |  |  |
| 8 | Standard columns on every table (identity id, tenant, audit columns, row version, soft delete) | DDS 1.3 |  |  |
| 9 | Plural snake_case table names; enums as PostgreSQL types from Appendix K | DDS 1.1, Appendix K |  |  |
| 10 | Composite tenant foreign keys between tenant tables | DDS 1.5 |  |  |
| 11 | Row-version trigger and EF concurrency token; a stale save answers 409 | DDS 1.8, AAS 4.5 |  |  |
| 12 | Audit row written in the same transaction; audit table append-only | AAS 5.1, DDS 5.1 |  |  |
| 13 | Outbox for after-commit events | AAS 5.2 |  |  |
| 14 | Response envelope and GEN- error codes | API 3.3, 16.1 |  |  |
| 15 | /api/v1 base; plural paths; actions as POST verbs; no DELETE on business records | API 3.1, 3.2 |  |  |
| 16 | Idempotency-Key and If-Match honoured | API 3.5, 3.6 |  |  |
| 17 | Correlation id and structured log fields; no secrets or personal data in logs | AAS 5.4 |  |  |
| 18 | A validator for every command | AAS 1.2 |  |  |
| 19 | Swagger generated and consistent with the specification | API 3.9 |  |  |
| 20 | Migrations are expand-then-contract and run by a separate role | AAS 4.7, 6.4 |  |  |
| 21 | Project references point inward only | AAS 1.2 |  |  |
| 22 | Times stored in UTC (timestamptz); money as decimal | DDS 1.10, AAS 4.8 |  |  |

11.4 Cloud: Working Choice and Staging Plan

Azure is the working choice, because the stack is ASP.NET Core with PostgreSQL and each component has a natural Azure service. The Owner confirms it before staging is provisioned; until then Open Item A8 stays open and nothing built depends on it.

| Component | Working choice (Azure) | AWS equivalent |
| API and worker hosting | App Service or Container Apps, two API instances | ECS or App Runner |
| PostgreSQL | Azure Database for PostgreSQL, flexible server, automatic backups and point-in-time recovery | RDS for PostgreSQL |
| Redis | Azure Cache for Redis | ElastiCache |
| Document storage | Blob Storage, private, versioning on | S3 |
| Secrets | Key Vault | Secrets Manager |
| Logs, metrics, alerts | Azure Monitor and Application Insights | CloudWatch |

- Choose an Indian region for data residency (AAS 6.7).
- Ask for a monthly cost estimate for the pilot size before confirming.
- Keep the code provider-neutral (S0-09) so a change of provider costs only an adapter.

11.5 Sprint 0 Exit Check and Deliverables

Exit check: a trivial change goes from pull request to a green pipeline; a deliberately broken tenant-isolation test turns the pipeline red; a new developer starts the whole local environment with one command; the gap analysis report exists.

Deliverables: the repository layout, the local environment, the baseline migration, the pipeline, the test harness, the API conventions skeleton, the staging plan, and the gap analysis report.

Not in Sprint 0: any screen, any business endpoint, any table of Sections 2 to 9, and the provisioning of staging.
