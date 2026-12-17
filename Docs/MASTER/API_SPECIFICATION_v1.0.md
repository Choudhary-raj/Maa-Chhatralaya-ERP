API Specification v1.0

Maa Chhatralaya Management Software (SaaS-ready). This is Phase 1 of the API Specification: the section structure, the naming rules and the contract rules every endpoint obeys. It contains no endpoint detail yet. Once the structure is approved, Phase 2 fills in each section using the template in Part 4. Status: outline approved; Phase 2 in progress. Written so far: Sections 2, 3, 4, 5 (attendance, leave, visitors and incidents), 6 (meals, delivery and inventory), 7, 8 (minimal accounting foundation), 9 (users, roles and staff), 13 (subscriptions and tenants) and 14 (support access), the error codes they use (Section 16) and the gaps found and closed by Amendments 1 to 4 (Part 8). The rest follow in the order of Part 2.

| Item | Value |
| Source documents | PRD v1.0 (frozen), DDS v1.0 (frozen), AAS v1.0 (approved) |
| Pending business decisions | #10 audit retention, #12 capacity targets, cloud provider, support grant length |
| Next step | Review Part 7 (pilot sections), then write the remaining sections |

Contents

1. How the specification will be written
2. Section structure (17 sections)
3. Common contract rules (the content of Section 1)
4. Endpoint template for Phase 2
5. Mapping of the old endpoint list (PRD F2)
6. Decisions to confirm and observations

---

1. How the Specification Will Be Written

| Phase | Work | Result |
| 1 (this document) | Fix the sections, the naming rules and the common contract rules | Outline approved and frozen |
| 2 | For each section, define every endpoint with the template in Part 4, one section at a time, in pilot order first | API Specification v1.0 |
| 3 | Generate the machine-readable contract (OpenAPI) from the approved text and check it against the code as it is built | Contract tests |

Every endpoint traces back to a module of AAS 2.2, a policy of AAS 3.4, events of Appendix M, an audit rule of Appendix N and tables of the DDS.

---

2. Section Structure

Sections follow the order you proposed. A few modules that have no section of their own are placed where their users work; the placement is listed in 2.2 and is open to change (Part 6).

2.1 The 17 Sections

| # | Section | AAS module | Main resources (plural paths under /api/v1) | Typical actions | Policy prefix | Pilot MVP |
| 1 | API Standards | All | Not a resource list; the rules in Part 3 |  |  | Yes |
| 2 | Authentication | Identity and Access | auth, auth/sessions, users/me | login, logout, refresh, change password, list and revoke own sessions | auth | Yes |
| 3 | Admissions | Admissions, Documents | customers, guardians, admissions, academic-sessions, consents, documents | confirm, check-in, give vacate notice, check-out, cancel, extend token, change type, transfer branch, promote, upload and download document | admissions, customers, documents | Yes |
| 4 | Property | Property | branches, branch-settings, buildings, floors, flats, rooms, beds, maintenance-tickets | generate structure in bulk, live bed map, allocate, release, shift bed, pass handover, report damage, start and complete maintenance, assign and close ticket | property | Yes (tickets later) |
| 5 | Attendance, Gate Pass, Visitors and Incidents | Attendance and Gate, Incidents | attendance-logs, leave-requests, visitors, incidents | record attendance, correct, approve and reject leave, issue emergency pass, record return, check in and out a visitor, review incident, post and waive fine | attendance, leave, visitors, incidents | Attendance and leave yes; visitors and incidents later |
| 6 | Meals, Delivery and Inventory | Meals and Delivery, Inventory and Vendors | meal-plans, customer-meal-plans, meal-eligibility, container-deliveries, stock-items, stock-transactions, vendors | kitchen headcount, approve extra plate, confirm delivery, record container return, record stock movement | meals, delivery, inventory | Meals yes; delivery and inventory later |
| 7 | Fees and Deposits | Fees and Deposits | fee-installments, discount-requests, penalty-waivers, security-deposits, pdc-register | generate installments, request, approve and reject discount, waive penalty, settle and refund deposit, deposit, clear, bounce and replace cheque | fees, deposits, pdc | Yes (cheques later) |
| 8 | Accounting | Accounting | account-heads, ledgers, vouchers, period-locks, reports | post, cancel and reverse voucher, close day, month and year, reopen period, trial balance, ledger, profit and loss | accounting | Minimal foundation with Fees in Sprint 7 |
| 9 | Staff, Users and Roles | Staff, Identity and Access | staff, staff-attendance, staff-handovers, users, roles | assign handover, revert handover, lock, unlock, exit, change role and permissions | staff, users, roles | Users and roles yes; staff later |
| 10 | CRM | CRM | leads, lead-follow-ups | log follow-up, convert, mark lost | crm | Later |
| 11 | Workflow | Workflow | tasks, approval-requests | assign, complete, cancel; request, review, approve, reject | workflow | Later |
| 12 | Notifications | Notifications | notifications | list, resend, delivery callback from providers | notifications | Later |
| 13 | Subscriptions and Tenants | Platform and Subscriptions | tenants, subscription-plans, tenant-subscriptions | create tenant, suspend, reactivate, activate plan, set expiry, issue invoice, change plan | platform | Tenant provisioning only |
| 14 | Support Access | Platform and Subscriptions | support-access-requests | request, approve, reject, close | support | Later |
| 15 | System | Audit, Platform | audit-logs, search, analytics, exports, imports, backups, restore-requests, tenant-settings, health | search across entities, export audit log, run import (dry-run first), request backup, request restore | system | Audit read and health yes |
| 16 | Error Codes | All | The catalogue of error codes |  |  | Yes |
| 17 | Offline Synchronization | Attendance, Visitors, Delivery | sync | download reference snapshot, upload a batch of offline records, read the result of each | sync | Later (attendance first) |

2.2 Where Modules Without Their Own Section Are Placed

| Module or table | Placed in | Reason |
| Documents (document_vault) | Section 3 | Mostly customer documents; staff and vendor documents use the same endpoints |
| Maintenance tickets | Section 4 | They belong to rooms and beds |
| Visitors, incidents | Section 5 | Warden's daily work |
| Delivery, inventory, vendors | Section 6 | Kitchen and delivery staff |
| Users, roles | Section 9 | Administered by the Owner with staff |
| Tenants, plans | Section 13 | Platform administration |
| Audit log, search, analytics, exports, imports, backups | Section 15 | Cross-module |

2.3 Section 17: Offline Synchronization

Attendance, visitor entries and container deliveries may need to work without a network. They share one design, so it has its own section.

Topics the section will define:

- What may be recorded offline (attendance logs, visitor entry and exit, delivery and container-return confirmations) and what may not (anything that moves money, approvals).
- A reference snapshot a device downloads before going offline (roster, today's meal and delivery lists).
- A batch upload where every record carries a client-made operation id, so a repeated upload never duplicates.
- Per-record results (accepted, rejected with reason, duplicate) so one bad record does not block the rest.
- Conflict rules: server time versus device time, a student already marked by another device, a leave approved in the meantime.
- Limits: batch size, how old a record may be, device identification, and the audit entry that marks a record as synced late.

---

3. Common Contract Rules (Section 1 of the Specification)

3.1 Paths and Naming

| Rule | Detail | Example |
| Base path | Every endpoint starts with /api/v1 | /api/v1/customers |
| Plural resource names | Resource names are plural, lowercase, kebab-case, taken from the DDS table name | /api/v1/fee-installments, /api/v1/vouchers |
| Uncountable names | Keep the table name | /api/v1/meal-eligibility, /api/v1/pdc-register |
| One id per level | A path carries at most one nested resource | /customers/{id}/guardians |
| Deeper relations | Use a filter on the flat resource | /documents?customerId=12 |
| Actions | A state change is a POST to a verb under the resource | /admissions/{id}/confirm, /leave-requests/{id}/return |
| Collection actions | A verb on the collection | /fee-installments/generate |
| Singular paths | Not allowed | /api/customer is wrong |
| The tenant | Never in the path; it comes from the token |  |

3.2 HTTP Verbs

| Verb | Use |
| GET | Read one or a list; never changes data |
| POST | Create, and every action or state transition |
| PATCH | Change some editable fields of a record; never the status |
| PUT | Replace a whole record; used only where a record has no state, such as settings |
| DELETE | Not used for business records, because nothing is hard-deleted. Allowed only for drafts and technical items, such as revoking a session |

Status changes always go through action endpoints, so each change has its own policy, validation, event and audit entry.

3.3 Request and Response Format

- JSON in and out, field names in camelCase.
- Identifiers are strings in JSON (a large number must not lose digits in a browser).
- Dates are YYYY-MM-DD; timestamps are ISO 8601 in UTC with a trailing Z.
- Money is a string with two decimals, for example "1250.00"; the currency is the tenant's.
- Enums are the PascalCase values of Appendix K, for example "ActiveResident".
- Empty values are null; a missing field means unchanged on PATCH.

Success response (PRD C5):

{ "success": true, "message": "Operation Successful", "data": { }, "meta": { } }

Error response:

{ "success": false, "message": "Amount exceeds the installment",
  "error": { "code": "FEE-004", "details": [ { "field": "amount", "message": "Must not exceed 1250.00" } ],
             "correlationId": "..." } }

| HTTP code | Meaning |
| 400 | Invalid input (format, missing field) |
| 401 | Not signed in, or the session is revoked |
| 403 | Signed in but not allowed (permission, scope, Owner-only, module hidden by mode or plan) |
| 404 | Not found, or not visible to this tenant |
| 409 | Changed by someone else, or an idempotency key reused with a different request |
| 422 | A business rule is broken, including a missing mandatory reason |
| 429 | Too many requests; the response says when to retry |
| 5xx | Server fault; the response carries only the correlation id |

3.4 Lists: Paging, Filtering, Sorting

- Paged lists: page (from 1) and pageSize (default 25, maximum 100); meta returns page, pageSize and totalCount.
- Cursor lists for large append-only data (attendance logs, audit logs, notifications): cursor and limit; meta returns nextCursor.
- Filters are plain query parameters named after fields: status=Overdue, branchId=3, from=2026-12-01, to=2026-12-31.
- Sorting: sort=dueDate,-amount (a minus sign means descending).
- Search text: q=... where a resource supports it, using the indexed search fields of the DDS.

3.5 Headers

| Header | Direction | Rule |
| Authorization: Bearer <token> | Request | Required on every endpoint except login and refresh |
| X-Branch-Id | Request | Optional; picks the branch for users who serve several. It is a scope selector, not an authorization mechanism: authorization always comes from the token, the role, the branch scope and the floor scope, and the server checks the header against the user's branches. Without it a tenant-level view is returned where the role allows it |
| X-Correlation-Id | Both | The client may send one; the server always returns one, and it appears in every error |
| Idempotency-Key | Request | Required on endpoints that move or post money and on other endpoints marked in Phase 2; a repeat with the same key and body returns the first result |
| If-Match | Request | Carries the record's version on PATCH, PUT and actions on versioned records |
| ETag | Response | The record's version (row_version) |
| Retry-After | Response | On 429 |

3.6 Concurrency, Idempotency and Reasons

- A PATCH, PUT or action on a versioned record must carry If-Match. A stale version returns 409 with a message to reload. For bed booking this is the first-save-wins rule.
- An Idempotency-Key reused with a different body returns 409; with the same body it returns the stored response.
- Where Appendix N says a reason is mandatory, the body has a required reason field; without it the answer is 422 before anything is saved.
- Owner-only or approval-needed actions return 403 for other roles, and 422 if the approver is the requester.

3.7 Policies, Events and Audit

- Every endpoint names its policy as module.action, for example fees.approve-discount, matching the role matrix (AAS 3.4).
- Every endpoint lists the events it raises (Appendix M names) and its audit behaviour (Appendix N: Yes, No or Conditional, reason, approver, retention category).
- Endpoints of a module hidden by the tenant's business mode or plan answer 403 with a module-hidden error code.

3.8 Bulk, Long-Running and File Endpoints

- Bulk: POST to a bulk action, for example /leave-requests/bulk-approve; the response lists the result of each item, so one failure never hides the others.
- Long-running work (exports, imports, backups) returns 202 with a task link; the task's state is read from /api/v1/tasks-status/{id} style resources defined in Section 15.
- Files: upload with multipart/form-data and type and size limits; download through a short-lived signed link returned by the API.

3.9 Versioning and Change

- Adding fields and endpoints is allowed within v1. Removing or changing the meaning of a field needs /api/v2.
- A deprecated endpoint answers with a Deprecation header and stays for an agreed period.
- The OpenAPI document is generated from the code and compared to this specification on every build.

3.10 Transaction Boundary Classes

Every write endpoint belongs to one class, which tells the implementation team what must succeed or fail together. For every write class, the events that need after-commit handling (notifications, analytics) are written to the outbox in the same transaction.

| Class | Meaning |
| T0 | Read only; nothing is written |
| T1 | Atomic write in one module; no audit entry |
| T2 | Atomic write in one module plus its audit entry, in the same transaction |
| T3 | Atomic write that also changes another module in the same transaction (for example bed state, meal eligibility), plus the audit entry |
| T4 | Atomic write that also posts a voucher through Accounting, plus the audit entry; Idempotency-Key required |
| T5 | Bulk: each item is its own transaction of the class shown, and the response lists a result per item; bulk generators that say all-or-nothing are one transaction instead |
| T6 | Security: changes credentials or sessions; session revocation is in the same transaction as the change; audit as Appendix N says |

Each section of Part 7 ends with a summary table that gives every endpoint's class.

---

4. Endpoint Template for Phase 2

Every endpoint in Sections 2 to 15 is written with the same fields.

| Field | Content |
| Endpoint and verb | Path under /api/v1 and the HTTP verb |
| Purpose | One sentence |
| Policy | module.action, and any Owner-only or approval rule |
| Request DTO | Fields, types, required or optional |
| Response DTO | Fields returned |
| Validation | Rules checked before anything is saved |
| Business rules | The rules from the PRD and the domain state machine it follows |
| Events raised | Names from Appendix M |
| Audit behaviour | Yes, No or Conditional; reason required; approval required; retention category (Appendix N) |
| Idempotency and concurrency | Whether Idempotency-Key and If-Match are required |
| Errors | The error codes it can return (Section 16) |
| Tables touched | DDS tables read and written |
| Transaction boundary | One of the classes T0 to T6 of Part 3.10: what is saved atomically, and whether the audit entry, other modules' changes and a voucher are written in the same transaction |

---

5. Mapping of the Old Endpoint List (PRD F2)

The PRD list used singular paths. All of them move to the rules in Part 3.

| Old endpoint | New endpoint |
| POST /api/auth/login, /logout, /refresh | POST /api/v1/auth/login, /logout, /refresh |
| POST /api/customer | POST /api/v1/customers |
| GET /api/customer/{id} | GET /api/v1/customers/{id} |
| POST /api/customer/convert | POST /api/v1/customers/{id}/change-type |
| POST /api/admission/confirm | POST /api/v1/admissions/{id}/confirm |
| POST /api/admission/checkin | POST /api/v1/admissions/{id}/check-in |
| GET /api/bed/live-map | GET /api/v1/beds/live-map |
| POST /api/bed/allocate | POST /api/v1/beds/{id}/allocate |
| POST /api/bed/shift | POST /api/v1/admissions/{id}/shift-bed |
| POST /api/attendance | POST /api/v1/attendance-logs |
| POST /api/leave | POST /api/v1/leave-requests |
| POST /api/leave/return | POST /api/v1/leave-requests/{id}/return |
| GET /api/leave/overdue | GET /api/v1/leave-requests?status=Overdue |
| GET /api/kitchen/dashboard | GET /api/v1/meal-eligibility/headcount |
| POST /api/kitchen/extra-plate | POST /api/v1/meal-eligibility/{id}/approve-extra-plate |
| GET /api/delivery/routes | GET /api/v1/container-deliveries?deliveryDate=... |
| POST /api/delivery/confirm | POST /api/v1/container-deliveries/{id}/confirm-delivery |
| POST /api/delivery/container-return | POST /api/v1/container-deliveries/{id}/return |
| POST /api/fees/generate | POST /api/v1/fee-installments/generate |
| POST /api/fees/discount-approve | POST /api/v1/discount-requests/{id}/approve |
| POST /api/pdc/bounce | POST /api/v1/pdc-register/{id}/bounce |
| POST /api/pdc/replacement | POST /api/v1/pdc-register/{id}/replacement |
| POST /api/voucher | POST /api/v1/vouchers |
| GET /api/reports/profit-loss | GET /api/v1/reports/profit-and-loss |
| POST /api/customers/transfer | POST /api/v1/customers/{id}/transfer-branch |
| POST /api/maintenance-tickets | POST /api/v1/maintenance-tickets |
| POST /api/incidents | POST /api/v1/incidents |
| GET /api/analytics/occupancy, /revenue | GET /api/v1/analytics/occupancy, /revenue |
| GET /api/audit | GET /api/v1/audit-logs |
| POST /api/system/backup | POST /api/v1/backups |
| POST /api/system/restore | POST /api/v1/restore-requests (the Owner requests, the platform team restores, per AAS decision A11) |

---

6. Decisions to Confirm and Observations

6.1 Decisions to Confirm Before Phase 2

| # | Decision | Proposal |
| P1 | Plural rule for uncountable table names | Keep the table name (meal-eligibility, pdc-register) |
| P2 | Identifiers as strings in JSON | Yes |
| P3 | Money as a two-decimal string | Yes |
| P4 | Branch selection by the X-Branch-Id header | Yes |
| P5 | Paging style | Page and size for normal lists, cursor for large append-only data |
| P6 | Endpoints that must carry Idempotency-Key | All that post a voucher or receipt, collect or refund money, generate installments or approve a discount; the full list is fixed in Phase 2 |
| P7 | Section placement of modules without their own section | As in 2.2 |
| P8 | Phase 2 order | Pilot MVP sections first: 2, 3, 4, 5, 6, 7, then 1 and 16 completed alongside, then the rest |

6.2 Observations for the Implementation Plan

- Decision: Sprint 7 becomes Fees plus a minimal Accounting foundation. Because Fees posts every receipt and deposit entry through Accounting, Sprint 7 also delivers ledgers, voucher header and entries, receipt voucher, deposit journal and period locks. The full Accounting module (reports, trial balance, profit and loss) stays in Sprint 8. This is specified as Section 8 below.
- Offline sync and device identity. Section 17 needs a way to identify a device (a registered device record or a device claim in the token). This is not yet in the DDS and will be decided when Section 17 is written.
- Tenant provisioning in the pilot. The pilot has one tenant. Section 13 can start with a provisioning routine run by the platform team and add the full tenant and plan endpoints with Sprint 12.

---

7. Phase 2: Endpoint Specification

Pilot sections come first: Identity and Access (Sections 2 and 9), Property (4), Admissions (3), Attendance (5) and Fees (7). Every endpoint obeys Part 3. Section numbers are those of Part 2.

7.0 Notation and Shared Types

| Notation | Meaning |
| name* | Required field |
| name? | Optional field |
| name[] | List of values |
| Enum names | Values from Appendix K and the DDS enum list |
| id, money, date, timestamp | String id, two-decimal string, YYYY-MM-DD, UTC ISO 8601 (Part 3.3) |
| +audit | The standard audit fields createdAt, createdBy, updatedAt, updatedBy |
| version | The record's row version; also sent as ETag and required back in If-Match |

- Every resource DTO carries id, version and +audit unless stated. Create and action endpoints return the updated resource.
- Result item (for bulk endpoints): { index, id?, outcome: Accepted or Rejected, error? }.
- Paged list: data is the list and meta holds page, pageSize, totalCount; cursor lists hold nextCursor.
- The Policy column gives module.action. The line under each table gives the default roles; Owner holds every policy except those reserved for platform roles.
- Events are names from Appendix M. Audit gives the Appendix N rule: Yes, Conditional or No, with reason (R) and approver (A) when required.
- Error codes are in Section 16; GEN- codes are general and apply to every endpoint, so only specific codes are listed per endpoint.

---

Section 2: Authentication APIs

Modules: Identity and Access. Tables: users, user_sessions, tenants, tenant_subscriptions.

2.1 DTOs

| DTO | Fields |
| LoginRequest | tenantCode*, username*, password*, deviceName? |
| TokenResponse | accessToken*, accessTokenExpiresAt*, refreshToken? (empty when the refresh token travels in the cookie), refreshTokenExpiresAt*, sessionId*, user* (CurrentUserDto), tenant* (TenantContextDto) |
| CurrentUserDto | id, username, displayName, userType, role {id, code, name}, permissions (module to levels), branches[] {id, code, name}, defaultBranchId?, floorScope[]?, mustChangePassword, mobile?, email?, guardianId?, customerId? |
| TenantContextDto | id, code, name, businessMode, enabledModules[], defaultLanguage, accessMode (Full, Grace or ReadOnly), graceEndsOn? |
| SessionDto | id, createdAt, lastUsedAt?, expiresAt, ipAddress?, userAgent?, isCurrent |

Platform users sign in with the reserved tenant code platform and have no tenant context.

2.2 Endpoints

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| POST /api/v1/auth/login | Public | LoginRequest | TokenResponse | The failure message never says which field was wrong. Checks: password hash, login_status Active, tenant Active, subscription valid. Creates a user_sessions row. Rate limited (5 failures in 15 minutes, then 15 minutes pause). If mustChangePassword is true, only change-password and logout work until it is done. Errors: AUTH-001 to AUTH-006 | UserLoggedIn (audit No); LoginFailed (audit Yes, Operational) |
| POST /api/v1/auth/refresh | Public, valid refresh token | refreshToken? (body, or the cookie) | TokenResponse | Rotates: the old token is revoked and a new session row is linked to it. A revoked token presented again revokes the whole token family. Errors: AUTH-007, AUTH-008, AUTH-004, AUTH-005 | UserSessionInvalidated on reuse (audit Yes) |
| POST /api/v1/auth/logout | auth.logout (any signed-in user) | none | data: null | Revokes the current session (reason Logout) | UserSessionInvalidated (audit Yes) |
| POST /api/v1/auth/change-password | auth.change-password | currentPassword*, newPassword* | data: null | Current password must match; the new password follows the password policy and differs from recent passwords. Revokes all other sessions (reason PasswordChanged) and clears mustChangePassword. Errors: AUTH-010, AUTH-011 | UserSessionInvalidated for each revoked session (audit Yes) |
| POST /api/v1/auth/forgot-password | Public | tenantCode*, username* | Same message for every input | Never reveals whether the user exists. Sends a reset link or one-time code to the registered mobile or email through Notifications. Rate limited. Uses the password_reset_tokens table (DDS 7.1.20) | PasswordResetRequested (audit Yes, Operational) |
| POST /api/v1/auth/reset-password | Public, valid reset token | resetToken*, newPassword* | data: null | Token is single-use and short-lived. Revokes all sessions of the user. Errors: AUTH-010, AUTH-013 | PasswordResetCompleted (audit Yes); UserSessionInvalidated for each revoked session (audit Yes) |
| GET /api/v1/auth/sessions | auth.sessions | none | SessionDto[] | Own active sessions only | none |
| DELETE /api/v1/auth/sessions/{id} | auth.sessions | none | data: null | Own sessions only; another user's session answers 404. Revokes that session (reason Logout) | UserSessionInvalidated (audit Yes) |
| POST /api/v1/auth/sessions/revoke-others | auth.sessions | none | { revokedCount } | Revokes every session except the current one | UserSessionInvalidated per session (audit Yes) |
| GET /api/v1/users/me | auth.me | none | CurrentUserDto | Permissions are what the front end uses to show or hide actions; the server still checks every call | none |
| PATCH /api/v1/users/me | auth.me | displayName?, mobile?, email? | CurrentUserDto | Cannot change username, role or type. If-Match required | audit No |

Default roles: every signed-in user holds auth.logout, auth.change-password, auth.sessions, auth.me.

Transaction boundaries (Section 2)

| Class | Endpoints |
| T0 | GET /auth/sessions, GET /users/me |
| T1 | PATCH /users/me, POST /auth/forgot-password |
| T2 | POST /auth/login (session row; audit on failure) |
| T6 | POST /auth/refresh, /auth/logout, /auth/change-password, /auth/reset-password, DELETE /auth/sessions/{id}, POST /auth/sessions/revoke-others |

---

Section 3: Admissions APIs

Modules: Admissions, Documents. Tables: customers, guardians, admissions, academic_sessions, consents, document_vault.

3.1 DTOs

| DTO | Fields |
| CustomerDto | customerCode, customerType, homeBranchId, fullName, gender, dateOfBirth?, mobile?, email?, bloodGroup?, healthNotes? (only with customers.view-sensitive), educationInstitutionName?, educationLevel? (School, College, Coaching, Other), classOrBatch?, isActive, currentAdmission? {id, admissionStatus, bedLabel?} |
| CustomerCreateRequest | customerType*, homeBranchId*, fullName*, gender*, dateOfBirth?, mobile?, email?, bloodGroup?, healthNotes?, educationInstitutionName?, educationLevel?, classOrBatch?, guardians[]? (GuardianInput; a ResidentStudent needs one primary) |
| GuardianDto / GuardianInput | fullName*, relation*, mobile*, alternateMobile?, isPrimary*, isEmergencyContact* |
| AcademicSessionDto | sessionCode, sessionName, startDate, endDate, sessionStatus |
| AdmissionDto | customerId, customerCode, customerName, academicSessionId, branchId, bedId?, bedLabel? (building, floor, room, bed), admissionStatus, tokenDueDate?, joiningDate, checkInDate?, vacateNoticeDate?, exitDate?, mealPlan? |
| ConsentDto | customerId, consentType, consentVersion, acceptedByGuardianId?, recordedByUserId?, acceptedAt, expiryDate?, consentStatus |
| DocumentDto | owner {type: Customer, Staff, Vendor or Incident; id}, documentType, fileName, contentType, fileSizeBytes, versionNumber, previousVersionId?, expiryDate?, documentStatus, uploadedAt, uploadedBy |

3.2 Customers and Guardians

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/customers | customers.view | Filters: q, customerType, homeBranchId, mobile, admissionStatus, paging | Paged CustomerDto | q searches name, code, mobile and guardian mobile through the DDS indexes. Support users see masked mobile numbers | none |
| POST /api/v1/customers | customers.create | CustomerCreateRequest | CustomerDto; meta.warnings lists a possible duplicate (same mobile) | Customer code comes from number_sequences, never reused. A ResidentStudent needs a primary guardian. A duplicate mobile is a warning, not an error | CustomerCreated (audit Yes) |
| GET /api/v1/customers/{id} | customers.view | none | CustomerDto | A parent sees only their own child; a student only themselves | none |
| PATCH /api/v1/customers/{id} | customers.edit | fullName?, gender?, dateOfBirth?, mobile?, email?, bloodGroup?, healthNotes?, educationInstitutionName?, educationLevel?, classOrBatch? | CustomerDto | If-Match. Code, type and branch cannot be changed here | audit No |
| POST /api/v1/customers/{id}/change-type | customers.change-type | newType*, reason? | CustomerDto | The same row keeps all history. Allowed between MessCustomer, ResidentStudent and MultiServiceCustomer; Former types are set by the system. Error: ADM-014 | CustomerTypeChanged (audit Yes) |
| POST /api/v1/customers/{id}/transfer-branch | customers.transfer-branch (Owner) | destinationBranchId*, effectiveDate*, destinationBedId?, reason* | CustomerDto | Ledger clearance verified first; history and ledgers stay. Errors: ADM-013, PRP-005 | BranchTransferCompleted (audit Yes, R, A Owner) |
| GET /api/v1/customers/{id}/guardians | customers.view | none | GuardianDto[] | none | none |
| POST /api/v1/customers/{id}/guardians | customers.edit | GuardianInput | GuardianDto | At most one primary; a new primary demotes the old one in the same transaction | audit No |
| GET /api/v1/guardians/{id} | customers.view | none | GuardianDto | none | none |
| PATCH /api/v1/guardians/{id} | customers.edit | any GuardianInput field | GuardianDto | If-Match. The only primary cannot be demoted without naming a new one. Error: ADM-010 | audit No |
| POST /api/v1/guardians/{id}/make-primary | customers.edit | none | GuardianDto | Swaps the primary guardian | audit No |
| POST /api/v1/guardians/{id}/portal-account | users.create | username? | UserDto (Section 9) | Creates a Parent user with a temporary password sent through Notifications; mustChangePassword is true | audit No |

Default roles: Warden and Owner hold all; Assistant Warden holds view within floor scope; Accountant holds customers.view.

3.3 Academic Sessions

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/academic-sessions | sessions.view | status? | AcademicSessionDto[] | none | none |
| POST /api/v1/academic-sessions | sessions.manage (Owner) | sessionCode*, sessionName*, startDate*, endDate* | AcademicSessionDto | Starts as Planned. endDate after startDate; unique code | audit No |
| GET /api/v1/academic-sessions/{id} | sessions.view | none | AcademicSessionDto | none | none |
| PATCH /api/v1/academic-sessions/{id} | sessions.manage | sessionName?, startDate?, endDate? | AcademicSessionDto | Only while Planned. If-Match | audit No |
| POST /api/v1/academic-sessions/{id}/activate | sessions.manage | lockCurrent? | AcademicSessionDto | Only one Active session. If another is Active the call fails (ADM-007) unless lockCurrent is true, which locks it in the same transaction | AcademicSessionActivated (audit Yes, A Owner) |
| POST /api/v1/academic-sessions/{id}/lock | sessions.manage | none | AcademicSessionDto | Active to Locked. Locked sessions refuse edits (ADM-006) | AcademicSessionLocked (audit Yes, A Owner) |
| POST /api/v1/academic-sessions/{id}/reopen | sessions.manage | reason* | AcademicSessionDto | Locked to Active only if no other session is Active | AcademicSessionReopened (audit Yes, R, A Owner) |
| POST /api/v1/academic-sessions/{id}/archive | sessions.manage | none | AcademicSessionDto | Only from Locked | AcademicSessionArchived (audit Yes, A Owner) |
| POST /api/v1/academic-sessions/{id}/promote-students | sessions.promote | targetSessionId*, customerIds[]? (default all ActiveResident), keepBed* | Result items | Idempotency-Key required. Creates the next-session admission for each customer; fee schedules are created separately | StudentPromoted per customer (audit Yes, A Owner/Warden) |

Default roles: Owner holds sessions.manage; Owner and Warden hold sessions.promote; Warden and Accountant hold sessions.view.

3.4 Admissions

Status changes follow the admission lifecycle (PRD C2 row 2). Each action refuses a wrong current status with ADM-002.

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/admissions | admissions.view | Filters: customerId, academicSessionId, admissionStatus, branchId, bedId, tokenDueBefore, paging | Paged AdmissionDto | Floor-scoped staff see only their floors | none |
| POST /api/v1/admissions | admissions.create | customerId*, academicSessionId*, branchId*, joiningDate*, bedId?, mealPlanId?, lunchLocation? | AdmissionDto (status ApplicationCreated) | Session must be Planned or Active (ADM-005). One live admission per customer and session. A meal plan creates the customer_meal_plans row | AdmissionCreated (audit Yes) |
| GET /api/v1/admissions/{id} | admissions.view | none | AdmissionDto | none | none |
| PATCH /api/v1/admissions/{id} | admissions.edit | joiningDate?, mealPlanId?, lunchLocation? | AdmissionDto | Before check-in only. If-Match | audit No |
| POST /api/v1/admissions/{id}/token | admissions.receive-token | bedId*, amount*, paymentMode*, referenceNo?, tokenDueDate* | AdmissionDto plus receipt voucher reference | Idempotency-Key required. Posts a receipt voucher through Accounting. Reserves the bed (Yellow). Errors: PRP-005, PRP-009, PRP-003 | TokenReceived (audit Yes, Financial), BedReserved (audit Yes) |
| POST /api/v1/admissions/{id}/extend-token | admissions.extend-token (Owner) | newTokenDueDate*, reason* | AdmissionDto | Only while status is Reserved | TokenExtended (audit Yes, R, A Owner) |
| POST /api/v1/admissions/{id}/confirm | admissions.confirm | documentsVerified*, termsAccepted* (both must be true) | AdmissionDto | From Reserved to AdmissionConfirmed. Required consents (hostel rules, privacy policy) must be Active | AdmissionConfirmed (audit Yes, A Owner/Warden) |
| POST /api/v1/admissions/{id}/cancel | admissions.cancel (Owner) | reason*, tokenOutcome* (Refund, Forfeit or NoToken), refundAmount? | AdmissionDto | Idempotency-Key required. Releases the bed (Green) and posts a refund or forfeiture entry through Accounting | AdmissionCancelled (audit Yes, R, A Owner), BedReleased (audit Yes) |
| POST /api/v1/admissions/{id}/check-in | admissions.check-in | checkInDate*, bedId? | AdmissionDto | From AdmissionConfirmed. The bed must be reserved for this admission; it turns Occupied (Red). Required consents must be Active (ADM-016) | StudentCheckedIn (audit Yes), BedAllocated (audit Yes) |
| POST /api/v1/admissions/{id}/shift-bed | admissions.shift-bed | toBedId*, effectiveDate*, feeEffectiveMode* (Immediate, NextBillingCycle, Custom), customEffectiveDate?, reason* | AdmissionDto plus shiftHistoryId and feeAdjustmentAmount | If-Match. Gender lock, capacity and bed availability checked. Writes bed_shift_history, a journal voucher for the fee change, and turns the vacated bed Blue | RoomShifted (audit Yes, A Warden/Owner) |
| GET /api/v1/admissions/{id}/shift-history | admissions.view | none | Shift history list | Reads bed_shift_history | none |
| POST /api/v1/admissions/{id}/give-vacate-notice | admissions.vacate-notice | expectedExitDate*, reason? | AdmissionDto | From ActiveResident or OnLeave to ExitProcess. The bed turns Blue (NoticePeriod) | VacateNoticeGiven (audit Yes) |
| POST /api/v1/admissions/{id}/check-out | admissions.check-out | exitDate* | AdmissionDto | From ExitProcess to CheckedOut. Refused while the deposit is unsettled (ADM-009) or dues remain unadjusted (ADM-008). The bed moves to InspectionPending (Blue); the customer type becomes FormerResident | StudentCheckedOut (audit Yes, A Owner/Warden) |

Default roles: Warden holds all except cancel and extend-token (Owner); Accountant holds view and receive-token.

3.5 Consents and Documents

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/customers/{id}/consents | consents.view | none | ConsentDto[] | none | none |
| POST /api/v1/customers/{id}/consents | consents.record | consentType*, consentVersion*, acceptedByGuardianId?, acceptedAt?, expiryDate? | ConsentDto | Either a guardian accepts, or staff records a paper consent. The same type and version cannot repeat | audit No |
| POST /api/v1/consents/{id}/revoke | consents.record | reason* | ConsentDto | A revoked consent is never edited back | audit No |
| POST /api/v1/documents | documents.upload | multipart: ownerType*, ownerId*, documentType*, file*, expiryDate? | DocumentDto | Type and size limits; malware scan first; stored under the tenant path. Errors: ADM-011, ADM-012 | audit No |
| GET /api/v1/documents | documents.view | Filters: ownerType, ownerId, documentType, documentStatus | Paged DocumentDto | none | none |
| GET /api/v1/documents/{id} | documents.view | none | DocumentDto | none | none |
| POST /api/v1/documents/{id}/new-version | documents.upload | multipart: file*, expiryDate? | DocumentDto | Creates a new row that points to the old one; the old version is kept | audit No |
| GET /api/v1/documents/{id}/download-link | documents.view | none | { url, expiresAt } | Short-lived signed link after tenant and permission checks | audit No |

Transaction boundaries (Section 3)

| Class | Endpoints |
| T0 | All GET endpoints, including shift-history and download-link |
| T1 | PATCH /customers/{id}, guardian create, edit and make-primary, portal-account, PATCH /academic-sessions/{id}, POST /academic-sessions, PATCH /admissions/{id}, consent record and revoke, document upload and new version (the file is stored first; a clean-up job removes a file whose row was not saved) |
| T2 | POST /customers, change-type, academic session activate, lock, reopen, archive, POST /admissions, extend-token, confirm, give-vacate-notice |
| T3 | transfer-branch, check-in (admission and bed), check-out (admission, bed and customer type) |
| T4 | token (voucher and bed reservation), cancel (voucher and bed release), shift-bed (journal voucher for the fee change and both beds) |
| T5 | promote-students (one transaction per customer) |

---

Section 4: Property APIs

Module: Property. Tables: branches, branch_settings, buildings, floors, flats, rooms, beds, bed_shift_history (read through Admissions). Maintenance tickets are specified with the later sections.

4.1 DTOs

| DTO | Fields |
| BranchDto | branchCode, branchName, address?, city?, state?, contactNumber?, isFlatModeEnabled, isActive |
| BranchSettingsDto | branchId, enabledAttendanceSources[], isNightRollCallEnabled, lateReturnGraceMinutes, alertParentOnOut, alertParentOnIn, alertParentOnLate, breakfastCutoffTime?, lunchCutoffTime?, eveningSnacksCutoffTime?, dinnerCutoffTime?, schoolStartTime?, schoolEndTime?, visitingHoursStart?, visitingHoursEnd?, eveningReturnCutoffTime?, tokenHoldDays?, staffAutoLockDays?, extraSettings? |
| BuildingDto | branchId, buildingCode, buildingName, genderLock?, isActive |
| FloorDto | branchId, buildingId, floorNumber, floorName?, genderLock?, isActive |
| FlatDto | branchId, floorId, flatNumber, isActive |
| RoomDto | branchId, floorId, flatId?, roomNumber, capacity, isAc, genderLock?, rentAmount?, bedCount, isActive |
| BedDto | branchId, roomId, bedCode, bedType, bedState, currentOccupant? {customerId, fullName}, label (building, floor, room, bed) |
| LiveMapDto | branchId, generatedAt, summary (count per bed state), buildings[] containing floors[], optional flats[], rooms[] and beds[] {id, bedCode, bedState, genderLock, occupant? {customerId, fullName, photoDocumentId?, classOrBatch?, feeStatus?, attendanceStatus?}}. Colors are chosen by the front end, never sent |

The occupant details appear only for callers who hold the matching view policy (admissions.view, fees.view-status, attendance.view).

4.2 Branches and Branch Settings

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/branches | property.view | isActive? | BranchDto[] | Only branches the user may serve | none |
| POST /api/v1/branches | property.manage-branches (Owner) | branchCode*, branchName*, address fields, isFlatModeEnabled* | BranchDto | Unique code. The plan's branch limit is checked (PRP-012). A branch_settings row with defaults is created in the same transaction | audit No |
| GET /api/v1/branches/{id} | property.view | none | BranchDto | none | none |
| PATCH /api/v1/branches/{id} | property.manage-branches | branchName?, address fields, isFlatModeEnabled? | BranchDto | If-Match. Flat mode cannot be switched off while flats exist (PRP-004) | audit No |
| POST /api/v1/branches/{id}/deactivate | property.manage-branches | reason* | BranchDto | Refused while any bed is Reserved, Occupied or in notice (PRP-010) | audit No |
| POST /api/v1/branches/{id}/activate | property.manage-branches | none | BranchDto | none | audit No |
| GET /api/v1/branch-settings/{branchId} | property.view | none | BranchSettingsDto | One row per branch | none |
| PUT /api/v1/branch-settings/{branchId} | property.settings (Owner) | The full BranchSettingsDto | BranchSettingsDto plus effectiveFrom | If-Match. The time zone is not a branch setting (Amendment 12); cut-off and visiting-hour times in pairs where a pair applies; day counts positive. A changed kitchen cut-off applies from the next day only | audit Update, retention Operational |

4.3 Buildings, Floors, Flats and Rooms

The four resources share one endpoint pattern. R stands for buildings, floors, flats or rooms.

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/R | property.view | Filters: branchId, parent id (buildingId, floorId, flatId), genderLock, isActive, paging | Paged list of the matching DTO | Floor-scoped staff see only their floors | none |
| GET /api/v1/R/{id} | property.view | none | The matching DTO | none | none |
| POST /api/v1/R | property.manage (Owner) | The fields below | The matching DTO | Codes unique in their scope (PRP-001). A gender lock must not contradict a lock above it (PRP-002). Flats are refused when the branch has flat mode off (PRP-004) | audit No |
| PATCH /api/v1/R/{id} | property.manage | Any editable field below | The matching DTO | If-Match. A code cannot change once beds exist. A lock cannot be changed to the opposite gender while beds below hold the other gender (PRP-002) | audit No |
| POST /api/v1/R/{id}/deactivate | property.manage | reason* | The matching DTO | Refused while any bed below is Reserved, Occupied or in notice (PRP-007) | audit No |
| POST /api/v1/R/{id}/activate | property.manage | none | The matching DTO | none | audit No |

Fields per resource:

| Resource | Create fields |
| buildings | branchId*, buildingCode*, buildingName*, genderLock? |
| floors | buildingId*, floorNumber*, floorName?, genderLock? |
| flats | floorId*, flatNumber* |
| rooms | floorId*, flatId?, roomNumber*, capacity* (at least 1), isAc*, genderLock?, rentAmount? |

The gender lock is never removed or flipped because a room happens to be empty; it stays until an Owner edits it deliberately.

4.4 Bulk Structure Generator

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| POST /api/v1/branches/{id}/generate-structure | property.generate (Owner) | dryRun?, buildings[]* each with buildingCode*, buildingName*, genderLock? and floors[]* each with floorNumber*, genderLock?, flats[]? (flatNumber, rooms inside) and rooms* (count or numbers[], numberPattern, capacity*, isAc*, bedType*, bedCodePattern*) | Counts of buildings, floors, flats, rooms and beds created, plus a preview list when dryRun is true | Idempotency-Key required. A dry run saves nothing. Everything or nothing is saved. Codes must be unique; flats only with flat mode; at most 2000 beds per call. Error: PRP-011 | PropertyStructureGenerated (audit Yes, A Owner) |

4.5 Beds and the Live Bed Map

Bed states change only through the endpoints below or through the admission actions of Section 3; a direct state edit does not exist. A wrong transition is refused with PRP-006. Every state-changing call needs If-Match, which gives first-save-wins when two people act on the same bed (PRP-005).

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/beds/live-map | property.view | branchId*, buildingId?, floorId?, genderLock?, bedState? | LiveMapDto | One call returns the whole map for the screen; never cached on the server | none |
| GET /api/v1/beds | property.view | Filters: branchId, roomId, floorId, bedState, genderLock, paging | Paged BedDto | none | none |
| GET /api/v1/beds/{id} | property.view | none | BedDto | none | none |
| POST /api/v1/beds | property.manage | roomId*, bedCode*, bedType* | BedDto | The room's bed count must stay within capacity (PRP-003) | audit No |
| PATCH /api/v1/beds/{id} | property.manage | bedCode?, bedType? | BedDto | If-Match. Not while the bed is Occupied | audit No |
| POST /api/v1/beds/{id}/allocate | property.allocate | admissionId*, overrideCapacity?, reason? | BedDto (state Reserved) | Reserves the bed (Yellow) for a confirmed admission with a future joining date. The bed must be Available (PRP-005). The customer's gender must match the lock (PRP-009). Only the Owner may set overrideCapacity, and then reason is required | BedReserved (audit Yes); RoomCapacityOverridden when overridden (audit Yes, R, A Owner); BedBookingConflictRejected on a lost race (audit No) |
| POST /api/v1/beds/{id}/release | property.allocate | reason* | BedDto (state Available) | Only from Reserved. Admission actions release their own beds; this is for a reservation made through allocate | BedReleased (audit Yes) |
| POST /api/v1/beds/{id}/pass-handover | property.handover | inspectionNotes? | BedDto (state Available) | Only from InspectionPending (Blue) after exit. Error: PRP-008 for any other state. Floor-scoped assistants may act only on their floors | BedHandoverPassed (audit Yes, A Warden/Owner) |
| POST /api/v1/beds/{id}/report-damage | property.handover | description*, photoDocumentIds[]? | BedDto (state Maintenance) | Only from InspectionPending | BedDamageReported (audit Yes) |
| POST /api/v1/beds/{id}/start-maintenance | property.maintain | reason* | BedDto (state Maintenance) | Only from Available. An occupied or reserved bed is refused (PRP-007) | BedMaintenanceStarted (audit Yes) |
| POST /api/v1/beds/{id}/complete-maintenance | property.maintain | notes? | BedDto (state Available) | Only from Maintenance | BedMaintenanceCompleted (audit Yes) |

Default roles: Owner holds all policies. Warden holds property.view, property.allocate, property.handover, property.maintain. Assistant Warden holds property.view and property.handover within floor scope. Accountant and Kitchen Incharge hold property.view without occupant details.

Transaction boundaries (Section 4)

| Class | Endpoints |
| T0 | All GET endpoints including live-map |
| T1 | Branch, building, floor, flat, room and bed create, edit, activate and deactivate; POST /beds and PATCH /beds/{id} |
| T2 | PUT /branch-settings/{branchId}, generate-structure (all-or-nothing), allocate, release, pass-handover, report-damage, start-maintenance, complete-maintenance |

---

Section 5: Attendance, Gate Pass, Visitors and Incidents APIs

Module: Attendance and Gate. Tables: attendance_logs, leave_requests, visitors, incidents (visitors and incidents are in 5.4 and 5.5).

Meal effects of leave (exclusion and reactivation) happen inside the leave endpoints in the same transaction, through the Meals module (AAS 2.3). Parent alerts go out after commit.

5.1 DTOs

| DTO | Fields |
| AttendanceLogDto | customerId, customerName, attendanceDate, eventTime, attendanceType, attendanceSource, attendanceStatus, correctsLogId?, remarks? |
| AttendanceMarkRequest | customerId*, attendanceType*, attendanceSource*, eventTime? (default now), attendanceStatus? (computed when empty), remarks? |
| AttendanceSummaryDto | date, branchId, present, absent, late, onLeave, outPass, holiday, out, overdue |
| LeaveRequestDto | customerId, customerName, roomLabel?, approvalStatus, leaveStatus? (empty until Approved), isEmergency, outTime?, expectedReturnTime, actualReturnTime?, requestedByGuardianId?, approvedBy?, approvedAt?, reason?, authorizationNote? |
| LeaveCreateRequest | customerId*, expectedReturnTime*, outTime?, reason*, authorizationNote? |
| MealImpactDto | reactivatedCount, needsExtraPlateApprovalCount (meals after the kitchen cut-off) |

5.2 Attendance

Only residents with a live admission can be marked (ATT-006). An event time in the future is refused (ATT-001).

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| POST /api/v1/attendance-logs | attendance.mark | AttendanceMarkRequest | AttendanceLogDto | When attendanceStatus is empty it is computed: Late when an In event is after the return time plus the grace minutes, OnLeave or OutPass when a leave or pass is active, otherwise Present (uses the branch setting eveningReturnCutoffTime). Parent alerts follow the branch settings | AttendanceMarked (audit No); LateArrivalRecorded (audit No); ManualAttendanceRecorded when the source is Manual (audit Conditional) |
| POST /api/v1/attendance-logs/bulk | attendance.mark | attendanceDate*, attendanceSource*, items[]* each customerId*, attendanceType*, attendanceStatus*, remarks? | Result items | Idempotency-Key recommended. For night roll-call and outage catch-up. One bad item never blocks the rest | As above for each item |
| GET /api/v1/attendance-logs | attendance.view | Filters: from, to, customerId, attendanceStatus, attendanceType, branchId, floorId, cursor | Cursor list of AttendanceLogDto | Floor-scoped staff see only their floors. A parent sees only their child | none |
| GET /api/v1/attendance-logs/summary | attendance.view | date*, branchId*, floorId? | AttendanceSummaryDto | Counts for the attendance dashboard | none |
| POST /api/v1/attendance-logs/{id}/correct | attendance.correct | attendanceStatus*, reason* | AttendanceLogDto (the new correction row) | The original row is never changed; the new row points to it through correctsLogId | AttendanceCorrected (audit Conditional, R) |

Default roles: Warden holds all; Assistant Warden holds mark and view within floor scope; Parent holds view for the own child.

5.3 Leave and Gate Pass

Leave has two layers (Amendment 1). The approval status is Requested, Approved, Rejected or Cancelled. The leave status is Active, Out, EarlyReturn, Returned or Overdue and is empty until the request is Approved (PRD C2 row 3). Staff-entered leave is Approved and Active at once. A parent's request starts as Requested and needs the Warden's approval.

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/leave-requests | leave.view | Filters: customerId, leaveStatus (use Overdue for the overdue list), approvalStatus, from, to, branchId, floorId, paging | Paged LeaveRequestDto | none | none |
| GET /api/v1/leave-requests/{id} | leave.view | none | LeaveRequestDto | none | none |
| POST /api/v1/leave-requests | leave.create (staff) or leave.request (parent, own child only) | LeaveCreateRequest | LeaveRequestDto | expectedReturnTime after now. A parent request has approval status Requested and the Warden is notified; a staff entry is Approved and Active at once and the parent is alerted with out time, expected return and note | LeaveRequested for a parent request (audit No) |
| POST /api/v1/leave-requests/{id}/approve | leave.approve | authorizationNote? | LeaveRequestDto (approval Approved, status Active) | Only from Requested (ATT-002). Needs the primary guardian's authorization on record (ATT-003) | LeaveApproved (audit Yes, A Warden) |
| POST /api/v1/leave-requests/{id}/reject | leave.approve | reason* | LeaveRequestDto (approval Rejected) | Only from Requested | LeaveRejected (audit Yes, R, A Warden) |
| POST /api/v1/leave-requests/{id}/cancel | leave.create or leave.request (own) | reason? | LeaveRequestDto (approval Cancelled) | Only before the student is Out | audit No |
| POST /api/v1/leave-requests/emergency | leave.emergency | customerId*, reason*, expectedReturnTime?, outTime? | LeaveRequestDto (Out, isEmergency true) | Instant pass for a medical or urgent case; the parent is alerted at once | EmergencyGatePassIssued (audit Yes, R); StudentMarkedOut (audit No) |
| POST /api/v1/leave-requests/{id}/mark-out | leave.mark-out | outTime? | LeaveRequestDto (Out) | Only from Active. Upcoming meals during the absence are excluded in the same transaction | StudentMarkedOut (audit No); MealAutoExcluded per meal (audit No) |
| POST /api/v1/leave-requests/{id}/return | leave.record-return | actualReturnTime? | LeaveRequestDto (Returned or EarlyReturn) plus MealImpactDto | From Out or Overdue. Before the kitchen cut-off the meals are reactivated automatically; after it they wait for an extra-plate approval (Meals section). Errors: ATT-004, ATT-005 | StudentReturned or EarlyReturnRecorded (audit No); MealReactivated (audit No) |
| POST /api/v1/leave-requests/{id}/verify-late-return | leave.verify | note? | LeaveRequestDto | Only for a late return; closes it as verified | LateReturnVerified (audit Conditional, A Warden) |
| POST /api/v1/leave-requests/bulk-approve | leave.approve | ids[]*, authorizationNote? | Result items | Each item approved on its own | LeaveApproved per item |

The change to Overdue is made by a background job, never by an endpoint.

Default roles: Warden holds all; Assistant Warden holds view, create, mark-out, record-return within floor scope; Parent holds request and view for the own child.

Transaction boundaries (Section 5)

| Class | Endpoints |
| T0 | All GET endpoints |
| T1 | POST /attendance-logs (not Manual), leave cancel, leave POST by a parent |
| T2 | POST /attendance-logs (Manual, Conditional audit), correct, leave approve, reject, verify-late-return |
| T3 | Leave POST by staff (parent alert, meal exclusion), emergency, mark-out and return (meal exclusion and reactivation in the same transaction) |
| T5 | attendance-logs/bulk and leave-requests/bulk-approve (one transaction per item) |

5.4 Visitors

Table: visitors. A visitor row exists only once the person has entered, so POST /visitors is the check-in; there is no separate check-in endpoint. The module is optional in Only Mess mode (PRD D1); where it is hidden, every endpoint answers GEN-009.

| DTO | Fields |
| VisitorDto | branchId, customerId?, customerName?, visitorName, visitorType (Parent, Relative, Courier, Vendor, Other), mobile?, purpose, entryTime, exitTime?, isInside, isOverstay (inside after the branch's visiting hours end) |
| VisitorEntryRequest | branchId*, visitorName*, visitorType*, purpose*, mobile?, customerId? (the student visited), entryTime? (default now) |

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/visitors | visitors.view | Filters: branchId, from, to, visitorType, customerId, status (Inside, Exited or Overstay), q (name or mobile), paging | Paged VisitorDto | The Inside filter is the list of people in the building now. Mobile numbers are masked in support views | none |
| GET /api/v1/visitors/{id} | visitors.view | none | VisitorDto | none | none |
| POST /api/v1/visitors | visitors.record | VisitorEntryRequest | VisitorDto | Entry time not in the future (VIS-004). A linked student must be a resident of the same branch (VIS-003). A family visit outside the visiting hours, or a Parent visitor whose mobile does not match any guardian of the student, returns the entry with meta.warnings (it is never refused) | VisitorEntered (audit No) |
| PATCH /api/v1/visitors/{id} | visitors.record | visitorName?, mobile?, purpose?, customerId?, visitorType? | VisitorDto | If-Match. Only while the visitor is inside. Corrections after exit are not allowed | audit No |
| POST /api/v1/visitors/{id}/check-out | visitors.record | exitTime? (default now) | VisitorDto | Not already checked out (VIS-001); exit not before entry (VIS-002) | VisitorExited (audit No) |

The overstay alert is raised by a background job (VisitorOverstayAlertRaised, audit No) and sent to the Warden through Notifications; no endpoint raises it.

Default roles: Warden and Assistant Warden hold visitors.view and visitors.record; a Security role (a custom role for gate staff) can hold the same two; Parent, Student, Kitchen Incharge and Runner hold none.

5.5 Incidents and Fines

Table: incidents (fines post through Accounting). Lifecycle: PRD C2 row 10: IncidentReported, UnderReview, then NoFine or FinePosted, then Waived or Settled, then Closed. Photo evidence is uploaded with POST /documents using ownerType Incident and the incident's id; the incident returns the list of its evidence documents.

| DTO | Fields |
| IncidentDto | branchId, customerId, customerName, incidentTime, narration, hasFine, fineAmount, incidentStatus, reportedBy, reviewedBy?, reviewedAt?, fineVoucher? {id, voucherNumber}, resolutionReason?, evidence[] (DocumentDto summaries) |
| IncidentCreateRequest | customerId*, incidentTime*, narration*, hasFine* (the Warden's fine flag), suggestedFineAmount? |

The suggested amount is kept in fineAmount until the Owner posts the fine, who may confirm or change it.

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/incidents | incidents.view | Filters: customerId, incidentStatus, hasFine, from, to, branchId, paging | Paged IncidentDto | Floor-scoped staff see only their floors | none |
| GET /api/v1/incidents/{id} | incidents.view | none | IncidentDto | none | none |
| POST /api/v1/incidents | incidents.report | IncidentCreateRequest | IncidentDto (IncidentReported) | Incident time not in the future (INC-005). A suggested amount is accepted only when hasFine is true (INC-003) | IncidentReported (audit Yes) |
| PATCH /api/v1/incidents/{id} | incidents.report | narration?, incidentTime?, hasFine?, suggestedFineAmount? | IncidentDto | If-Match. Only while IncidentReported (INC-001) | audit No |
| POST /api/v1/incidents/{id}/review | incidents.review | note? | IncidentDto (UnderReview) | Only from IncidentReported. Records the reviewer | IncidentReviewStarted (audit Yes, Operational) |
| POST /api/v1/incidents/{id}/dismiss | incidents.review | resolutionReason* | IncidentDto (NoFine) | Only from UnderReview | IncidentDismissed (audit Yes, R, A Owner or Warden) |
| POST /api/v1/incidents/{id}/post-fine | incidents.post-fine (Owner) | fineAmount*, remarks? | IncidentDto (FinePosted) | Idempotency-Key required. Only from UnderReview, and only when hasFine is true (INC-002). Amount above zero (INC-003). Posts a journal voucher to the customer's receivable and fine income, and stores it as fineVoucher | FinePosted (audit Yes, Financial, A Owner) |
| POST /api/v1/incidents/{id}/waive | incidents.waive-fine (Owner) | reason* | IncidentDto (Waived) | Idempotency-Key required. Only from FinePosted. Posts the reversal voucher | FineWaived (audit Yes, R, A Owner, Financial) |
| POST /api/v1/incidents/{id}/settle | incidents.settle | paymentMode*, referenceNo?, bankLedgerId?, paymentDate? | IncidentDto (Settled) plus receipt voucher reference | Idempotency-Key required. Only from FinePosted. This is settlement by payment. Settlement from the deposit is done by the deposit deductions of Section 7, which mark the fine Settled in the same transaction (INC-004 if tried here) | FineSettled (audit Yes, Financial) |
| POST /api/v1/incidents/{id}/close | incidents.review | note? | IncidentDto (Closed) | Only from NoFine, Waived or Settled | IncidentClosed (audit Yes, Operational) |

Default roles: Owner holds all. Warden holds view, report and review. Assistant Warden holds view and report within floor scope. Accountant holds view and settle. Parent, Student, Kitchen Incharge and Runner hold none.

Transaction boundaries (visitors and incidents)

| Class | Endpoints |
| T0 | All GET endpoints |
| T1 | POST /visitors, PATCH /visitors/{id}, check-out, PATCH /incidents/{id} |
| T2 | POST /incidents, review, dismiss, close |
| T4 | post-fine, waive, settle (the voucher and the incident status change together) |

---

Section 6: Meals, Delivery and Inventory APIs

Modules: Meals and Delivery; Inventory and Vendors. Tables: meal_plans, meal_plan_slots, customer_meal_plans, meal_eligibility, container_deliveries, vendors, stock_items, stock_transactions.

Rules specific to this section

1. Stock quantity is never edited directly. current_quantity changes only through the six stock transaction types of Appendix K: Purchase, Issue, Consumption, Adjustment, Transfer, Return. No endpoint accepts a quantity on a stock item (INV-001). A transaction is never edited or deleted; a mistake is corrected by an Adjustment or a Return.
2. Meal eligibility rows are made by the system (from customer meal plans, leave and the kitchen cut-off). Users approve, serve and read them; they do not create or edit them.
3. Vouchers are posted by Accounting (AAS 2.3). Purchases, returns and vendor payments in this section call Accounting's posting interface in the same transaction.
4. Meal changes apply to future dates only (PRD M4.2).

6.1 DTOs

| DTO | Fields |
| MealPlanDto | planCode, planName, monthlyPriceAmount?, slots[] (Breakfast, Lunch, EveningSnacks, Dinner), isActive |
| CustomerMealPlanDto | customerId, customerName, mealPlanId, planName, lunchLocation? (HostelDining, SchoolBulkContainer, IndividualTiffin), effectiveFrom, effectiveTo? |
| MealEligibilityDto | customerId, customerName, roomLabel?, mealDate, mealSlot, mealStatus, lunchLocation?, leaveRequestId?, extraPlateApprovedBy?, extraPlateApprovedAt? |
| HeadcountDto | branchId, mealDate, slots[] each mealSlot, cutoffTime?, cutoffPassed, planned (Eligible and Reactivated), served (Consumed), excludedOnLeave (AutoExcluded), missed, pendingExtraPlates, byLocation {HostelDining, SchoolBulkContainer, IndividualTiffin} (lunch only) |
| ContainerDeliveryDto | branchId, customerId?, customerName?, deliveryDate, locationName, containerCount (the expected quantity), deliveredQuantity, returnedQuantity, runnerUserId, runnerName, deliveryStatus (Pending, Delivered, PartiallyDelivered, Returned, Cancelled), deliveredAt?, returnedAt?, exceptionNote?, daysOutstanding (days since delivery while not Returned) |
| VendorDto | vendorCode, vendorName, vendorCategory, contactPerson?, mobile?, email?, gstNumber?, address?, ledgerId, isActive |
| StockItemDto | branchId, itemCode, itemName, unit, currentQuantity, averageCostAmount, reorderLevel, isLow (quantity at or below the re-order level), isActive |
| StockTransactionDto | stockItemId, itemName, txnType, txnDate, quantity, quantityEffect (signed), unitCostAmount?, vendorId?, voucherId?, transferBranchId?, relatedTxnId?, reason?, createdAt, createdBy |

6.2 Meal Plans and Customer Plans

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/meal-plans | meals.view | isActive? | MealPlanDto[] | none | none |
| GET /api/v1/meal-plans/{id} | meals.view | none | MealPlanDto | none | none |
| POST /api/v1/meal-plans | meals.manage-plans | planCode*, planName*, monthlyPriceAmount?, slots[]* | MealPlanDto | Unique code. At least one slot and no repeats (MEL-002). Full Day Meal lists all four slots. Service categories (PRD Amendment 5) are NOT IMPLEMENTED and have no API yet | audit No |
| PATCH /api/v1/meal-plans/{id} | meals.manage-plans | planName?, monthlyPriceAmount?, slots[]? | MealPlanDto | If-Match. A slot change applies from the next day for everyone on the plan | audit No |
| POST /api/v1/meal-plans/{id}/deactivate | meals.manage-plans | reason* | MealPlanDto | Refused while a customer's current plan period uses it (MEL-003) | audit No |
| GET /api/v1/customer-meal-plans | meals.view or meals.view-own | Filters: customerId, mealPlanId, activeOn, branchId, paging | Paged CustomerMealPlanDto | A parent or student sees only their own | none |
| GET /api/v1/customer-meal-plans/{id} | meals.view | none | CustomerMealPlanDto | none | none |
| POST /api/v1/customer-meal-plans | meals.assign-plan | customerId*, mealPlanId*, lunchLocation?, effectiveMode* (Immediate, NextBillingCycle, Custom), customEffectiveDate? | CustomerMealPlanDto plus feeAdjustmentAmount | Idempotency-Key required. The new period starts on the chosen date and closes the previous period the day before, in the same transaction; periods never overlap (MEL-004). When a plan is being replaced the start must be tomorrow or later (MEL-001); a first plan may start today. A price change posts a journal voucher: an increase is a debit, a decrease a credit (PRD D8) | MealPlanChanged (audit Yes, Operational) |
| POST /api/v1/customer-meal-plans/{id}/end | meals.assign-plan | endDate*, reason? | CustomerMealPlanDto | End date tomorrow or later. Future meal rows after it are removed by the next generation run | MealPlanChanged (audit Yes, Operational) |

6.3 Meal Eligibility, Headcount and Extra Plates

Meal status follows PRD C2 row 4.

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/meal-eligibility/headcount | meals.view | branchId*, mealDate? (default today), mealSlot? | HeadcountDto | Counts exclude customers on leave. Served from mv_meal_counts for past days and live for today | none |
| GET /api/v1/meal-eligibility | meals.view | Filters: branchId*, mealDate*, mealSlot, mealStatus, lunchLocation, customerId, floorId, paging | Paged MealEligibilityDto | none | none |
| GET /api/v1/meal-eligibility/{id} | meals.view | none | MealEligibilityDto | none | none |
| POST /api/v1/meal-eligibility/{id}/approve-extra-plate | meals.approve-extra-plate (Kitchen Incharge or Owner) | reason* | MealEligibilityDto (Reactivated) | For a student who returned after the kitchen cut-off. The meal must be AutoExcluded or Missed and the student's leave must be Returned (MEL-006). Records the approver and time. From Missed back to Reactivated is allowed for an approved extra plate (Amendment 4) | ExtraPlateApproved (audit Yes, R, A Kitchen Incharge or Owner) |
| POST /api/v1/meal-eligibility/{id}/mark-served | meals.serve | servedAt? | MealEligibilityDto (Consumed) | Only from Eligible or Reactivated (MEL-005) | MealServed (audit No) |
| POST /api/v1/meal-eligibility/bulk-mark-served | meals.serve | branchId*, mealDate*, mealSlot*, customerIds[]? (default everyone Eligible or Reactivated) | Result items | The kitchen's end-of-meal action. Each row is its own transaction | MealServed per row (audit No) |
| POST /api/v1/meal-eligibility/generate | meals.generate | branchId*, fromDate*, toDate* | Result per date | Future dates only. Creates the missing rows from active customer meal plans and removes none that are already Consumed. Safe to repeat. A background job does the same every day | MealEligibilityGenerated (audit No) |

The change to AutoExcluded and Reactivated is made by the leave endpoints (Section 5.3), and the change to Missed by the kitchen cut-off job, never by a meal endpoint.

Default roles: Kitchen Incharge holds all meals.* except assign-plan (office staff and Owner); Warden holds meals.view; Accountant holds meals.view; Parent and Student hold meals.view-own.

6.4 Container Delivery

Lifecycle: Pending (planned) to Delivered (or PartiallyDelivered) to Returned; a delivery can be Cancelled while Pending. The Runner sees and acts only on deliveries assigned to them. Returning the empty container is its own action, return.

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/container-deliveries | delivery.view | Filters: branchId*, deliveryDate, deliveryStatus, runnerUserId, locationName, customerId, pendingReturn (true lists Delivered and PartiallyDelivered ones not yet returned), paging | Paged ContainerDeliveryDto | A Runner gets only their own. pendingReturn=true is the pending-returns screen, with daysOutstanding | none |
| GET /api/v1/container-deliveries/{id} | delivery.view | none | ContainerDeliveryDto | none | none |
| POST /api/v1/container-deliveries | delivery.plan | branchId*, deliveryDate*, locationName*, containerCount*, runnerUserId*, customerId? (for an individual tiffin) | ContainerDeliveryDto (Pending) | Container count above zero (DLV-002). The runner must be an active Runner of the branch | audit No |
| POST /api/v1/container-deliveries/generate | delivery.plan | branchId*, deliveryDate*, defaultRunnerUserId? | Result items | Builds the day's list from the lunch headcount: one bulk delivery per school or place and one per individual tiffin. Uses each customer's education institution name as the delivery place | audit No |
| PATCH /api/v1/container-deliveries/{id} | delivery.plan | locationName?, containerCount?, runnerUserId? | ContainerDeliveryDto | If-Match. Only while Pending (DLV-001) | audit No |
| POST /api/v1/container-deliveries/{id}/confirm-delivery | delivery.confirm | deliveredAt?, deliveredQuantity? (default containerCount), exceptionNote? | ContainerDeliveryDto (Delivered or PartiallyDelivered) | One-touch for the Runner. a deliveredQuantity below containerCount makes it PartiallyDelivered and needs an exceptionNote (GEN-008); it cannot exceed containerCount (DLV-002). Only from Pending (DLV-001) | ContainerDelivered (audit No); DeliveryExceptionRecorded when partial (audit Conditional) |
| POST /api/v1/container-deliveries/{id}/return | delivery.return-container | returnedAt?, returnedQuantity? (default all still out), note? | ContainerDeliveryDto (Returned) | The explicit empty-container return. Only from Delivered or PartiallyDelivered (DLV-001); the returned quantity is added to what is already back and cannot exceed the delivered quantity (DLV-002); the status becomes Returned when every delivered container is back, and stays as it is while some are still out | ContainerReturned (audit No) |
| POST /api/v1/container-deliveries/{id}/record-exception | delivery.confirm | exceptionNote* | ContainerDeliveryDto | Records a problem (missing or damaged container, a student not found). The status does not change, so the container stays in the pending-returns list | DeliveryExceptionRecorded (audit Conditional, R) |
| POST /api/v1/container-deliveries/{id}/cancel | delivery.plan | reason* | ContainerDeliveryDto (Cancelled) | Only from Pending | audit No |

Default roles: Runner holds delivery.view, delivery.confirm and delivery.return-container for their own deliveries; Kitchen Incharge holds all delivery.*; Warden holds delivery.view.

6.5 Vendors

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/vendors | vendors.view | Filters: vendorCategory, isActive, q, paging | Paged VendorDto | none | none |
| GET /api/v1/vendors/{id} | vendors.view | none | VendorDto | none | none |
| POST /api/v1/vendors | vendors.manage | vendorCode*, vendorName*, vendorCategory*, contactPerson?, mobile?, email?, gstNumber?, address? | VendorDto | Unique code (VND-001). Accounting creates the vendor's ledger under the vendor payables head in the same transaction | audit No |
| PATCH /api/v1/vendors/{id} | vendors.manage | Any editable field except the code | VendorDto | If-Match | audit No |
| POST /api/v1/vendors/{id}/deactivate | vendors.manage | reason* | VendorDto | A vendor with transactions is deactivated, never deleted. No purchase or payment can then be made (VND-003) | audit No |
| GET /api/v1/vendors/{id}/payable | vendors.view-balance | none | ledgerId, balance | The vendor ledger balance, read from Accounting | none |
| POST /api/v1/vendors/{id}/payments | vendors.pay | amount*, paymentMode*, paymentDate?, referenceNo?, bankLedgerId?, narration? | voucher {id, voucherNumber} | Idempotency-Key required. Posts a payment voucher: debit the vendor ledger, credit Cash or Bank. The vendor must be active (VND-003) | VendorPaymentMade (audit Yes, Financial) |

6.6 Stock Items and Stock Transactions

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/stock-items | inventory.view | Filters: branchId*, q, lowStock, isActive, paging | Paged StockItemDto | lowStock=true is the low-stock alert list | none |
| GET /api/v1/stock-items/{id} | inventory.view | none | StockItemDto | none | none |
| POST /api/v1/stock-items | inventory.manage | branchId*, itemCode*, itemName*, unit*, reorderLevel? | StockItemDto (quantity 0) | Unique code in the branch (PRP-001 style, INV-009). Any quantity in the request is refused (INV-001) | audit No |
| PATCH /api/v1/stock-items/{id} | inventory.manage | itemName?, unit?, reorderLevel? | StockItemDto | If-Match. The unit cannot change once transactions exist (INV-003). Never a quantity (INV-001) | audit No |
| POST /api/v1/stock-items/{id}/deactivate | inventory.manage | reason* | StockItemDto | Only at quantity zero (INV-004) | audit No |
| GET /api/v1/stock-transactions | inventory.view | Filters: stockItemId, branchId, txnType, vendorId, from, to, cursor | Cursor list of StockTransactionDto | none | none |
| GET /api/v1/stock-transactions/{id} | inventory.view | none | StockTransactionDto | none | none |

There is no PATCH, PUT or DELETE for stock transactions. Each type has its own create endpoint. All of them refuse a date inside a closed period (GEN-011) and a result below zero (INV-002), and all lock the stock item row while they run (AAS 4.5).

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| POST /api/v1/stock-transactions/purchases | inventory.purchase | stockItemId*, quantity*, unitCostAmount*, vendorId*, txnDate*, referenceNo? | StockTransactionDto plus voucher | Idempotency-Key required. Quantity above zero (INV-005). Adds to stock and posts a journal voucher on credit: debit stock in hand, credit the vendor ledger (system ledgers StockInHand and VendorPayable). Payment is a separate vendor payment | StockPurchased (audit Yes, Financial) |
| POST /api/v1/stock-transactions/issues | inventory.issue | stockItemId*, quantity*, txnDate*, note? | StockTransactionDto | Stock leaves the store for the kitchen. Posts no voucher itself; its cost goes into the daily ration-cost journal (Open Item #15) | StockIssued (audit Conditional) |
| POST /api/v1/stock-transactions/consumptions | inventory.issue | stockItemId*, quantity*, txnDate*, note? | StockTransactionDto | Stock used directly without an issue (for example gas or milk). Same cost handling as an issue | StockConsumed (audit Conditional) |
| POST /api/v1/stock-transactions/adjustments | inventory.adjust | stockItemId*, quantityDelta* (signed, not zero), txnDate*, reason* | StockTransactionDto | A count correction. Reason mandatory (GEN-008) | StockAdjusted (audit Yes, R) |
| POST /api/v1/stock-transactions/transfers | inventory.transfer | stockItemId*, quantity*, destinationBranchId*, txnDate*, note? | The source StockTransactionDto and the matching destination one | One transaction for both branches. The destination must already have the same item code (INV-006) and differ from the source (INV-008). The two rows point to each other through relatedTxnId | StockTransferred (audit Yes) |
| POST /api/v1/stock-transactions/returns | inventory.return | stockItemId*, quantity*, vendorId*, relatedPurchaseId?, txnDate*, reason? | StockTransactionDto plus voucher | Idempotency-Key required. Goods returned to the vendor. Not more than the purchase quantity still in stock (INV-007). Posts the reversing journal at the purchase cost | StockReturned (audit Yes) |

Default roles: Kitchen Incharge holds inventory.view, inventory.issue, inventory.purchase, inventory.return, inventory.transfer, inventory.adjust and vendors.view; Accountant holds vendors.manage, vendors.pay, vendors.view-balance, inventory.view; Owner holds all; Warden holds inventory.view. Kitchen Incharge never holds vendors.pay (PRD C2: no access to money movement).

Transaction boundaries (Section 6)

| Class | Endpoints |
| T0 | All GET endpoints |
| T1 | Meal plan create, edit and deactivate; customer-meal-plans/{id}/end; mark-served; container delivery plan, edit, confirm-delivery (not partial), return, cancel; vendor edit and deactivate; stock item create, edit and deactivate |
| T2 | approve-extra-plate, record-exception and a partial confirm-delivery, stock issues, consumptions and adjustments |
| T3 | POST /vendors (vendor and its ledger), stock transfers (two branches in one transaction) |
| T4 | POST /customer-meal-plans (journal voucher for the price change), stock purchases and returns, vendor payments |
| T5 | bulk-mark-served, meal-eligibility/generate, container-deliveries/generate (one transaction per row or per date) |

---

Section 7: Fees and Deposits APIs

Module: Fees and Deposits. Tables: fee_installments, discount_requests, penalty_waivers, security_deposits, pdc_register.

Every money-moving endpoint here posts its voucher through Accounting (AAS 2.3, Section 8), in the same transaction, and requires Idempotency-Key. The payment modes are Cash, BankTransfer, Upi, Cheque and Card (payment_mode_enum). Which ledgers a posting uses is set by the built-in system ledgers (DDS 7.1.21).

7.1 DTOs

| DTO | Fields |
| FeeInstallmentDto | customerId, customerName, admissionId, academicSessionId, installmentNumber, dueDate, installmentAmount, discountAmount, penaltyAmount, paidAmount, balanceAmount (computed), installmentStatus, pdcId?, discountReason? |
| ScheduleRequest | mode* (AnnualPackage, Monthly or Custom), totalAmount?, installments[]* each dueDate*, amount*; proRataFrom? for a mid-session joiner |
| PaymentRequest | amount*, paymentMode*, paymentDate? (default today), referenceNo?, pdcId?, bankLedgerId? (default the Bank system ledger), remarks? |
| PaymentResult | installment (FeeInstallmentDto), receiptVoucher {id, voucherNumber, voucherDate} |
| DiscountRequestDto | customerId, admissionId, feeInstallmentId?, requestedAmount, discountReason, reasonNote?, requestStatus, approverId?, approvedAmount?, decisionComment?, decidedAt? |
| PenaltyWaiverDto | feeInstallmentId, waivedAmount, waiverNote, waivedBy, reversalVoucherId |
| SecurityDepositDto | customerId, admissionId, depositAmount, damageDeduction, fineDeduction, feeDeduction, otherDeduction, refundAmount?, depositStatus, collectedVoucherId?, refundVoucherId?, settledAt? |
| SettlementPreviewDto | depositAmount, suggestedDamageDeduction, suggestedFineDeduction (posted fines), suggestedFeeDeduction (unpaid installments), suggestedRefund |
| PdcDto | customerId, parentPdcId?, chequeNumber, bankName, chequeDate, chequeAmount, pdcStatus, depositedOn?, clearedOn?, bounceReason?, bouncePenaltyAmount, receiptVoucherId?, feeInstallmentId? |

7.2 Installments and Payments

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/fee-installments | fees.view | Filters: customerId, admissionId, academicSessionId, installmentStatus, dueFrom, dueTo, branchId, paging | Paged FeeInstallmentDto | A parent sees only their child | none |
| GET /api/v1/fee-installments/{id} | fees.view | none | FeeInstallmentDto | none | none |
| GET /api/v1/fee-installments/summary | fees.view | customerId?, admissionId?, branchId? | totalDue, totalPaid, totalOverdue, nextDueDate | Read model for dashboards and the parent portal | none |
| POST /api/v1/fee-installments/generate | fees.generate | admissionId* or bulk academicSessionId*, branchId?, customerIds[]?; schedule* (ScheduleRequest) | Result items | Idempotency-Key required. Schedule amounts must add up to totalAmount (FEE-013). A second generation for the same admission is refused (FEE-009). Session must be Planned or Active (FEE-014) | InstallmentGenerated (audit Yes, Financial) |
| POST /api/v1/fee-installments/{id}/payments | fees.collect | PaymentRequest | PaymentResult | Idempotency-Key required. Status must be Open, PartiallyPaid or Overdue (FEE-001). Amount not above the balance (FEE-002). Posts a receipt voucher; status becomes PartiallyPaid or Paid. Refused in a closed period | PaymentReceived or InstallmentPartiallyPaid (audit Yes, Financial) |
| GET /api/v1/fee-installments/{id}/receipts | fees.view | none | Receipt voucher references | Receipts are read in Section 8 | none |
| POST /api/v1/fee-installments/{id}/penalties | fees.post-penalty | amount*, reason* | FeeInstallmentDto | Idempotency-Key required. Posts a journal voucher for the penalty | PenaltyPosted (audit Yes, Financial) |

7.3 Discounts and Penalty Waivers

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/discount-requests | fees.view | Filters: requestStatus, customerId, admissionId, paging | Paged DiscountRequestDto | none | none |
| GET /api/v1/discount-requests/{id} | fees.view | none | DiscountRequestDto | none | none |
| POST /api/v1/discount-requests | fees.request-discount | admissionId*, feeInstallmentId?, requestedAmount*, discountReason* (Siblings, OneTimePayment, Other), reasonNote? | DiscountRequestDto | reasonNote required when the reason is Other. One open request per installment (FEE-004). Requested amount within the installment (FEE-003) | DiscountRequested (audit Yes, R) |
| POST /api/v1/discount-requests/{id}/approve | fees.approve-discount (Owner) | approvedAmount? (default the requested amount), reason* | DiscountRequestDto | Idempotency-Key required. The approver is not the requester. Posts a journal voucher and sets the installment's discountAmount in one transaction | DiscountApproved (audit Yes, R, A Owner) |
| POST /api/v1/discount-requests/{id}/reject | fees.approve-discount (Owner) | comment* | DiscountRequestDto | Only from Requested or UnderReview | DiscountRejected (audit Yes, R, A Owner) |
| GET /api/v1/penalty-waivers | fees.view | Filters: feeInstallmentId, paging | Paged PenaltyWaiverDto | none | none |
| POST /api/v1/penalty-waivers | fees.waive-penalty (Owner) | feeInstallmentId*, waivedAmount*, waiverNote* | PenaltyWaiverDto | Idempotency-Key required. Waived amount within the installment's penalty (FEE-005). Posts the reversal voucher | PenaltyWaived (audit Yes, R, A Owner) |

7.4 Security Deposits

Lifecycle: PRD C2 row 7. Settlement order: deposit minus damage, minus fine, minus outstanding fee, minus other approved charges equals the refund.

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/security-deposits | deposits.view | Filters: customerId, admissionId, depositStatus, paging | Paged SecurityDepositDto | none | none |
| GET /api/v1/security-deposits/{id} | deposits.view | none | SecurityDepositDto | none | none |
| POST /api/v1/security-deposits | deposits.collect | customerId*, admissionId*, depositAmount*, paymentMode*, referenceNo? | SecurityDepositDto plus receipt voucher reference | Idempotency-Key required. One deposit per admission (FEE-012). Posted to the deposit liability head, never to income | SecurityDepositCollected (audit Yes, Financial) |
| GET /api/v1/security-deposits/{id}/settlement-preview | deposits.settle | none | SettlementPreviewDto | Read only; suggests deductions from posted fines, unpaid installments and damage found at inspection | none |
| POST /api/v1/security-deposits/{id}/start-settlement | deposits.settle | none | SecurityDepositDto (UnderSettlement) | Only from Collected (FEE-006) | DepositSettlementStarted (audit Yes, A Owner/Accountant) |
| PUT /api/v1/security-deposits/{id}/deductions | deposits.settle | damageDeduction?, fineDeduction?, feeDeduction?, otherDeduction?, otherReason? (required when otherDeduction is above 0) | SecurityDepositDto (DamageAdjusted or FeeAdjusted) | If-Match. Deductions may not exceed the deposit (FEE-007). Fine deductions must match posted fines; fee deductions must match unpaid installments, which are then adjusted through a journal voucher | audit Yes, Financial |
| POST /api/v1/security-deposits/{id}/calculate-refund | deposits.settle | none | SecurityDepositDto (RefundCalculated) | Sets refundAmount by the settlement formula | audit Yes, Financial |
| POST /api/v1/security-deposits/{id}/refund | deposits.refund (Owner, delegated to Accountant) | paymentMode*, referenceNo? | SecurityDepositDto (Refunded) | Idempotency-Key required. Only from RefundCalculated with a refund above zero (FEE-008). Posts a payment voucher | DepositRefunded (audit Yes, A Owner/Accountant) |
| POST /api/v1/security-deposits/{id}/close | deposits.settle | none | SecurityDepositDto (Closed) | Only when the deposit is fully consumed (refund of zero) | DepositClosed (audit Yes) |

7.5 Post-Dated Cheques (PDC)

Lifecycle: PRD C2 row 6. A cheque received posts no income; a cleared cheque posts a receipt.

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/pdc-register | pdc.view | Filters: customerId, pdcStatus, chequeDateFrom, chequeDateTo, paging | Paged PdcDto | Used for the clearance queue | none |
| GET /api/v1/pdc-register/{id} | pdc.view | none | PdcDto with the replacement chain | none | none |
| POST /api/v1/pdc-register | pdc.receive | customerId*, chequeNumber*, bankName*, chequeDate*, chequeAmount*, feeInstallmentId? | PdcDto (PendingDeposit) | Unique cheque number per bank (FEE-011). No voucher is posted | PdcReceived (audit Yes, Financial) |
| POST /api/v1/pdc-register/{id}/deposit | pdc.deposit | depositedOn* | PdcDto (UnderClearance) | Only from PendingDeposit (FEE-010) | PdcDeposited (audit Yes) |
| POST /api/v1/pdc-register/{id}/clear | pdc.clear | clearedOn*, bankReference? | PdcDto (Cleared) plus receipt voucher reference | Idempotency-Key required. Only from UnderClearance. Applies the amount to the linked installment | PdcCleared (audit Yes, Financial) |
| POST /api/v1/pdc-register/{id}/bounce | pdc.bounce | bounceReason*, penaltyAmount? | PdcDto (Bounced) | Idempotency-Key required. Keeps the original row, posts the bounce penalty and returns the installment to Overdue | PdcBounced (audit Yes, Financial) |
| POST /api/v1/pdc-register/{id}/replacement | pdc.replace | kind* (Cheque or Cash); for Cheque: chequeNumber*, bankName*, chequeDate*, chequeAmount*; for Cash: amount*, paymentMode* | PdcDto (the replacement, linked to its parent) | Idempotency-Key required for Cash. Only from Bounced. A cheque replacement joins the chain through parentPdcId | ReplacementChequeLinked (audit Yes, A Accountant/Owner) |

Default roles: Accountant holds all Fees policies except the Owner-only ones (fees.approve-discount, fees.waive-penalty, and deposits.refund unless delegated). Warden holds fees.view-status (a status badge only) and fees.request-discount. Parent holds fees.view and receipt download for the own child.

Transaction boundaries (Section 7)

| Class | Endpoints |
| T0 | All GET endpoints including summary, receipts and settlement-preview |
| T2 | POST /discount-requests, reject, pdc-register receive and deposit, start-settlement, PUT deductions (the deduction journal is T4 when it adjusts installments), calculate-refund, close |
| T4 | payments, penalties, discount approve, penalty-waivers, deposit collect and refund, PDC clear, bounce, replacement (Cash) |
| T5 | fee-installments/generate when used in bulk (one transaction per admission; under the accrual model each also posts a journal voucher, so each item is T4) |

---

Section 8: Accounting APIs (Minimal Foundation for Sprint 7)

Module: Accounting. Tables: account_heads, ledgers, vouchers, voucher_entries, period_locks. This pass specifies only the foundation that Fees needs: ledgers, vouchers (header and entries), receipt and journal posting, and period locks. Reports (trial balance, general ledger, profit and loss, day book) come with Sprint 8.

Posting interface. Fees, Admissions and other modules do not call these endpoints. They call Accounting's internal posting interface inside their own transaction (AAS 2.3). The endpoints below are for the Accountant's own screens and for manual vouchers.

8.1 What Each Fees Action Posts

Accounting Policy Decision Required Before Build (Open Item #13). The table shows the recommended accrual model: an installment is booked as a receivable when it is generated, and a payment moves cash or bank against that receivable. Under a cash-basis policy, receipts would credit FeeIncome directly, and generating installments, penalties and discounts would post nothing until paid. The API does not change either way, because every endpoint posts through Accounting; only the ledgers used, and whether generation posts a voucher, differ. Ledgers are found by their system role (DDS 7.1.21).

| Action | Voucher | Debit | Credit |
| Installments generated | Journal (JV) | AccountsReceivable | FeeIncome (or unearned fee income, per the policy) |
| Token received | Receipt (RV) | Cash or Bank, by payment mode | TokenAdvanceLiability |
| Token refunded | Payment (PV) | TokenAdvanceLiability | Cash or Bank |
| Token forfeited | Journal (JV) | TokenAdvanceLiability | FeeIncome |
| Installment payment, PDC cleared | Receipt (RV) | Cash or Bank | AccountsReceivable |
| Security deposit collected | Receipt (RV) | Cash or Bank | SecurityDepositLiability |
| Penalty posted, cheque-bounce penalty | Journal (JV) | AccountsReceivable | PenaltyIncome |
| Discount approved | Journal (JV) | DiscountAllowed | AccountsReceivable |
| Penalty waived | Journal (JV) | PenaltyIncome | AccountsReceivable |
| Deposit deduction for unpaid fees | Journal (JV) | SecurityDepositLiability | AccountsReceivable |
| Deposit deduction for fines | Journal (JV) | SecurityDepositLiability | FineIncome |
| Deposit deduction for damage | Journal (JV) | SecurityDepositLiability | DamageRecoveryIncome |
| Deposit refunded | Payment (PV) | SecurityDepositLiability | Cash or Bank |
| Bed shift: fee increase | Journal (JV) | AccountsReceivable | FeeIncome |
| Bed shift: fee decrease | Journal (JV) | FeeIncome | AccountsReceivable |
| Stock purchase on credit | Journal (JV) | StockInHand | The vendor's ledger (under VendorPayable's head) |
| Vendor payment | Payment (PV) | The vendor's ledger | Cash or Bank |
| Stock returned to a vendor | Journal (JV) | The vendor's ledger | StockInHand |
| Daily ration cost (issues and consumptions) | Journal (JV), one per branch per day | RationExpense | StockInHand |

8.2 DTOs

| DTO | Fields |
| AccountHeadDto | headCode, headName, headType (Asset, Liability, Income, Expense), parentAccountHeadId?, isSystemHead |
| LedgerDto | accountHeadId, ledgerCode, ledgerName, customerId?, vendorId?, systemRole? (set only on the built-in ledgers), openingBalance (debit positive, credit negative), isActive |
| VoucherDto | voucherNumber, voucherType, voucherDate, voucherStatus, branchId, customerId?, referenceNo?, narration?, totalAmount, reversalOfVoucherId?, statusReason?, entries[] each ledgerId, ledgerName, debitAmount, creditAmount, lineNarration? |
| PostVoucherRequest | voucherType*, voucherDate*, branchId*, customerId?, referenceNo?, narration?, entries[]* each ledgerId*, debitAmount? or creditAmount?, lineNarration? |
| PeriodLockDto | branchId, lockType, periodStartDate, periodEndDate, lockStatus, lockedBy, lockedAt, reopenedBy?, reopenedAt?, reopenReason? |

8.3 Endpoints

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/account-heads | accounting.view | headType? | AccountHeadDto[] | none | none |
| POST /api/v1/account-heads | accounting.manage | headCode*, headName*, headType*, parentAccountHeadId? | AccountHeadDto | Unique code. System heads are created by provisioning and cannot be edited | audit No |
| PATCH /api/v1/account-heads/{id} | accounting.manage | headName?, parentAccountHeadId? | AccountHeadDto | If-Match. The type cannot change once ledgers have entries (ACC-009). A system head is refused (ACC-008) | audit No |
| GET /api/v1/ledgers | accounting.view | Filters: accountHeadId, customerId, vendorId, isActive, paging | Paged LedgerDto | none | none |
| POST /api/v1/ledgers | accounting.manage | accountHeadId*, ledgerCode*, ledgerName*, customerId?, vendorId? | LedgerDto | Unique code; not both customer and vendor. The opening balance is set only by the opening-balance import, never here | audit No |
| PATCH /api/v1/ledgers/{id} | accounting.manage | ledgerName?, isActive? | LedgerDto | If-Match. A ledger with entries is deactivated, never deleted. A built-in system ledger cannot be changed or deactivated (ACC-010) | audit No |
| GET /api/v1/vouchers | accounting.view | Filters: voucherType, voucherStatus, from, to, customerId, branchId, q (number), paging | Paged VoucherDto without entries | Parents and students see only their own receipts through fees.view | none |
| GET /api/v1/vouchers/{id} | accounting.view | none | VoucherDto with entries | none | none |
| POST /api/v1/vouchers | accounting.post | PostVoucherRequest | VoucherDto (Posted) | Idempotency-Key required. At least two lines; each line has exactly one of debit or credit above zero (ACC-003); total debit equals total credit (ACC-001); ledgers active (ACC-002); date not in a closed period (GEN-011). The number comes from number_sequences per branch and type | VoucherPosted (audit Yes, Financial) |
| POST /api/v1/vouchers/{id}/cancel | accounting.cancel | reason* | VoucherDto (Cancelled) | Only a Posted voucher dated in a day that is still open, and with nothing posted against it (ACC-004). A cancelled voucher is excluded from balances | VoucherCancelled (audit Yes, R) |
| POST /api/v1/vouchers/{id}/reverse | accounting.reverse | reason*, reversalDate? | The reversal VoucherDto | Idempotency-Key required. Posts a new voucher with opposite entries, linked through reversalOfVoucherId; the original becomes Reversed. Not twice (ACC-005); not in a closed period | VoucherReversed (audit Yes, R) |
| GET /api/v1/period-locks | accounting.view | Filters: branchId, lockType, lockStatus | PeriodLockDto[] | none | none |
| POST /api/v1/period-locks/close | accounting.close | branchId*, lockType* (Day, Month, Year), periodStartDate*, periodEndDate* | PeriodLockDto (Locked) | Day close locks cash, receipts and expenses; month close locks ledgers, stock and entries; year close locks the financial year and creates the opening balances through a background job. A period may be closed once (ACC-006) | DayClosed, MonthClosed or YearClosed (audit Yes; month and year A Owner) |
| POST /api/v1/period-locks/{id}/reopen | accounting.reopen (Owner only) | reason* | PeriodLockDto (Reopened) | Only a Locked period (ACC-007) | PeriodReopened (audit Yes, R, A Owner) |

Default roles: Accountant holds all except accounting.reopen; Owner holds all; others hold none (Warden, Assistant Warden, Kitchen Incharge and Runner have no Accounting access).

Transaction boundaries (Section 8)

| Class | Endpoints |
| T0 | All GET endpoints |
| T1 | Account head and ledger create and edit |
| T2 | period-locks/close, period-locks/{id}/reopen, vouchers/{id}/cancel |
| T4 | POST /vouchers and reverse (the voucher and its entries are one transaction; entries are checked for balance at commit) |

---

Section 9: Staff, Users and Roles APIs

Modules: Identity and Access. Tables: users, system_roles. Staff records, staff attendance, leave, handovers and exit are in 9.4 to 9.8.

9.1 DTOs

| DTO | Fields |
| UserDto | username, displayName, userType, role {id, code, name}, mobile?, email?, loginStatus, lastLoginAt?, mustChangePassword, guardianId?, customerId?, lockedAt?, lockedReason? |
| UserCreateRequest | username*, displayName*, userType* (Staff, Parent or Student), roleId*, mobile?, email?, guardianId? (Parent), customerId? (Student) |
| UserCreateResponse | UserDto plus temporaryPassword shown once; it is also sent through Notifications |
| RoleDto | roleCode, roleName, isBuiltIn, permissions (module to levels), userCount, isActive |
| PermissionCatalogueDto | modules[] each module, levels[] (View, Create, Edit, Approve, Cancel, Export, Override), ownerOnlyActions[] |

9.2 Users

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/users | users.view | Filters: userType, roleId, loginStatus, q, paging | Paged UserDto | Platform users are never listed to tenants | none |
| POST /api/v1/users | users.create | UserCreateRequest | UserCreateResponse | Unique username in the tenant (USR-001). A Parent needs guardianId and a Student needs customerId; the role's type must match (USR-006). Creates mustChangePassword = true | audit No |
| GET /api/v1/users/{id} | users.view | none | UserDto | none | none |
| PATCH /api/v1/users/{id} | users.edit | displayName?, mobile?, email? | UserDto | If-Match. Username and type cannot change | audit No |
| POST /api/v1/users/{id}/change-role | users.change-role (Owner) | roleId*, reason* | UserDto | Revokes all of the user's sessions in the same transaction. The last Owner cannot be moved away from Owner (USR-004) | StaffPermissionChanged (audit Yes, R, A Owner) |
| POST /api/v1/users/{id}/lock | users.lock | reason* | UserDto (Locked) | Revokes all sessions. Platform events for automatic locks are raised by the system, not here | ManualUserLocked (audit Yes, R, A Owner) |
| POST /api/v1/users/{id}/unlock | users.unlock (Owner only) | reason* | UserDto (Active) | Not for an Exited user (AUTH-003) | ManualUserUnlocked (audit Yes, R, A Owner); StaffUnlocked instead when the user is an auto-locked staff login |
| POST /api/v1/users/{id}/reset-password | users.reset-password | none | temporaryPassword shown once | Sets mustChangePassword, revokes all sessions, sends the new password through Notifications | UserPasswordResetByAdmin (audit Yes, A Owner) |

Exit is done through the staff endpoints (later sections), which end the user's sessions at once.

9.3 Roles and Permissions

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/roles | roles.view | isActive? | RoleDto[] | Shows the tenant's roles and the built-in templates | none |
| GET /api/v1/roles/{id} | roles.view | none | RoleDto | none | none |
| GET /api/v1/permissions/catalogue | roles.view | none | PermissionCatalogueDto | Drives the permission matrix screen | none |
| POST /api/v1/roles | roles.create (Owner) | roleCode*, roleName*, permissions* | RoleDto | Unique code. A custom role can never hold an Owner-only action (USR-005) | StaffPermissionChanged (audit Yes, R, A Owner) |
| PATCH /api/v1/roles/{id} | roles.edit (Owner) | roleName?, permissions?, reason* | RoleDto | If-Match. A built-in role cannot be renamed or lose its core rights (USR-002); the Owner role is fixed (USR-003). Revokes the sessions of every user in the role | StaffPermissionChanged (audit Yes, R, A Owner) |
| POST /api/v1/roles/{id}/deactivate | roles.edit (Owner) | reason* | RoleDto | Refused while users hold the role (USR-007) | StaffPermissionChanged (audit Yes, R, A Owner) |

Default roles: Owner holds all; Accountant holds users.view; no other built-in role holds user or role management.

Transaction boundaries (Section 9)

| Class | Endpoints |
| T0 | All GET endpoints |
| T1 | POST /users, PATCH /users/{id} |
| T6 | change-role, lock, unlock, reset-password, role PATCH and deactivate (sessions revoked in the same transaction) |
| T2 | POST /roles |

9.4 Staff Records

Tables: staff, staff_floor_scopes. Staff are employees with or without a login. Salary, advances and deductions are not part of this section (they come with the payroll tables, DDS 7.5). Staff lifecycle: PRD C2 row 8.

| DTO | Fields |
| StaffDto | employeeCode, fullName, mobile?, staffCategory (Office, Kitchen, Temporary, Housekeeping, Security), designation?, branchId, joiningDate, exitDate?, staffStatus (Created, Active, OnLeave, TemporaryHandover, AutoLocked, Exited), hasLogin, userId?, loginStatus?, roleName?, autoLockAfterDays?, floorScope[] {floorId, label}, activeHandover? {id, direction (Given or Received), counterpartName, startDate, endDate?} |
| StaffCreateRequest | branchId*, fullName*, mobile?, staffCategory*, designation?, joiningDate*, autoLockAfterDays? (login staff only), floorIds[]?, login? {username*, roleId*, email?} |

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/staff | staff.view | Filters: branchId, staffCategory, staffStatus, hasLogin, q, paging | Paged StaffDto | none | none |
| GET /api/v1/staff/{id} | staff.view | none | StaffDto | none | none |
| POST /api/v1/staff | staff.create (Owner) | StaffCreateRequest | StaffDto (Active) | The employee code comes from number_sequences. With a login, a user is created in the same transaction with a temporary password sent through Notifications (USR-001 if the username exists). autoLockAfterDays is allowed only with a login (STF-002); the branch default is used when omitted. Floors must belong to the branch (STF-009) | StaffCreated (audit Yes, A Owner) |
| PATCH /api/v1/staff/{id} | staff.edit | fullName?, mobile?, designation?, staffCategory?, autoLockAfterDays? | StaffDto | If-Match. Not for an Exited staff member (STF-005). The branch and the employee code cannot change | audit No |
| POST /api/v1/staff/{id}/create-login | staff.create (Owner) | username*, roleId*, email? | StaffDto | For staff created without a login. Only one login per staff member (STF-003). The role must be a Staff-type role (USR-006) | audit No |
| PUT /api/v1/staff/{id}/floor-scopes | staff.floor-scope (Owner) | floorIds[]*, reason* | StaffDto | Replaces the whole set. Floors of the staff member's branch only (STF-009). Takes effect at once because scope is read on every request | StaffPermissionChanged (audit Yes, R, A Owner) |

9.5 Staff Attendance and Leave

Table: staff_attendance. Attendance of every staff member, login or not, is marked by a Warden or the Owner. It feeds the absence alerts and the auto-lock (9.8).

| DTO | Fields |
| StaffAttendanceDto | staffId, staffName, attendanceDate, attendanceStatus (Present, Absent, Late, OnLeave, Holiday), markedBy |

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/staff-attendance | staff.view-attendance | Filters: branchId*, from, to, staffId, attendanceStatus, paging | Paged StaffAttendanceDto | none | none |
| POST /api/v1/staff-attendance | staff.mark-attendance | attendanceDate*, items[]* each staffId*, attendanceStatus* | Result items | One row per staff member and date (a repeat is refused). Not a future date, not before joining, not after exit (STF-004). Each item is its own transaction | StaffAttendanceMarked (audit No) |
| PATCH /api/v1/staff-attendance/{id} | staff.mark-attendance | attendanceStatus* | StaffAttendanceDto | If-Match. The Warden may correct the same day; an older date needs the Owner (staff.correct-attendance) | audit No |
| POST /api/v1/staff/{id}/start-leave | staff.manage-leave | expectedReturnDate?, reason? | StaffDto (OnLeave) | From Active only (STF-001). The leave dates are not stored beyond the status (gap G-20) | StaffLeaveStarted (audit Conditional) |
| POST /api/v1/staff/{id}/end-leave | staff.manage-leave | returnDate? | StaffDto (Active) | From OnLeave or TemporaryHandover. If a handover is active it is reverted in the same transaction and the delegate's temporary rights end | TemporaryHandoverReverted when a handover ended (audit Yes); an event for the leave end is gap G-21 |

9.6 Temporary Handover

Table: staff_handovers. When a staff member is on leave the Owner delegates their duties to another. The delegate's effective rights are their own role plus the active handover's dutyScope, worked out on every request and cached with the handover's version (AAS 5.5), so they end the moment the handover ends.

| DTO | Fields |
| StaffHandoverDto | fromStaff {id, name}, toStaff {id, name}, dutyScope {permissions[], floorIds[]}, startDate, endDate?, revertedAt?, assignedBy, isActive |

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/staff-handovers | staff.view | Filters: fromStaffId, toStaffId, isActive, paging | Paged StaffHandoverDto | none | none |
| GET /api/v1/staff-handovers/{id} | staff.view | none | StaffHandoverDto | none | none |
| POST /api/v1/staff-handovers | staff.handover (Owner only) | fromStaffId*, toStaffId*, dutyScope*, startDate*, endDate? | StaffHandoverDto | The delegating staff member must be OnLeave with no active handover (STF-007); the delegate must be Active and a different person. The duty scope may hold only permissions the delegating staff member's role has, never an Owner-only action, and only that member's floors (STF-006). If the scope holds any permission, the delegate needs a login (STF-008). End date not before the start (STF-011). Moves the staff member to TemporaryHandover | TemporaryHandoverAssigned (audit Yes, A Owner) |
| POST /api/v1/staff-handovers/{id}/revert | staff.handover (Owner only) | reason? | StaffHandoverDto | Ends the handover early; the delegating staff member returns to OnLeave. Reverting is also done automatically on end-leave and exit | TemporaryHandoverReverted (audit Yes) |

9.7 Exit and Unlock

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| POST /api/v1/staff/{id}/exit | staff.exit (Owner only) | exitDate*, reason* | StaffDto (Exited) | One transaction does all of this: sets the status and exitDate; sets the linked user's login_status to Exited and revokes every session (reason UserExited); reverts every handover the person gave or received; keeps all history and audit. Exit cannot be undone (STF-005). The last Owner cannot exit (USR-004). From any status except Exited | StaffExited (audit Yes, R, A Owner); UserSessionInvalidated per session (audit Yes); TemporaryHandoverReverted per handover (audit Yes) |
| POST /api/v1/staff/{id}/unlock | staff.unlock (Owner only) | reason* | StaffDto (Active) | Only from AutoLocked (STF-010). Sets the linked user back to Active. This is the only way out of AutoLocked | StaffUnlocked (audit Yes, R, A Owner) |

A staff login locked by hand (POST /users/{id}/lock) leaves the staff status unchanged; its unlock is POST /users/{id}/unlock. An automatic lock is unlocked here.

9.8 Automatic Actions (No Endpoints)

These run as background jobs (AAS 5.6) and have no endpoint.

| Job | When | What it does |
| Staff absence check | Daily, per branch | Looks at the day's staff attendance. For staff without a login, an Absent day raises OwnerAbsenceAlertRaised; nothing is locked, so the Owner can delegate. For staff with a login, it counts consecutive unexcused days (Absent, or no mark on a day when the branch marked other staff); OnLeave and Holiday are excused. When the count reaches the staff member's autoLockAfterDays it does the lock below. A day on which nobody was marked at all is skipped, so a missed marking day never locks anyone |
| Auto-lock | At the count above | One transaction: staff status AutoLocked, linked user Locked, all sessions revoked (reason UserLocked), the Owner alerted. Raises StaffAutoLocked (audit Yes, actor System). Only the Owner unlocks (9.7) |

Default roles: Owner holds all staff.* policies. Warden holds staff.view, staff.view-attendance and staff.mark-attendance. Accountant holds staff.view. Assistant Warden, Kitchen Incharge and Runner hold none.

Transaction boundaries (staff)

| Class | Endpoints |
| T0 | All GET endpoints |
| T1 | PATCH /staff/{id}, create-login (user and staff link), PATCH /staff-attendance/{id} |
| T2 | PUT floor-scopes, start-leave |
| T3 | POST /staff (staff, user, scopes), end-leave (staff and handover), handover assign and revert (staff status and handover), exit (staff, user, sessions, handovers), unlock (staff and user) |
| T5 | POST /staff-attendance (one transaction per item) |

---

Section 13: Subscriptions and Tenants APIs

Module: Platform and Subscriptions. Tables: tenants, subscription_plans, tenant_subscriptions, usage_metrics. This section is the platform control plane: it is used only by platform users (sign-in with tenant code platform) and, for the read-only GET /subscription, by a tenant's Owner.

Boundaries that never change

- Platform users have no tenant context. They can see tenant records, plans, subscriptions and aggregate usage, and nothing inside a tenant's business data. Business data is reachable only through a support grant (Section 14).
- Super Admin never gets accounting, ledger, discount or refund permissions (PRD C2).
- All events here are written to the audit log with scope Platform.
- The business mode is changed by the tenant's Owner (Section 15), because Appendix N requires the Owner's approval. The platform side controls only which modes a plan allows.

13.1 DTOs

| DTO | Fields |
| TenantDto | tenantCode, tenantName, businessMode, tenantStatus (Active or Suspended), defaultPrivacyMode, currentSubscription? {id, planCode, planName, subscriptionStatus, startDate, expiryDate, daysRemaining} |
| TenantProvisionRequest | tenantCode*, tenantName*, businessMode*, planId*, subscriptionStartDate*, subscriptionExpiryDate*, owner* {username*, displayName*, mobile*, email?}, firstBranch* {branchCode*, branchName*, address?, city?, state?, isFlatModeEnabled*, timeZone?}, firstAcademicSession? {sessionCode*, sessionName*, startDate*, endDate*}, defaultPrivacyMode? (default MASKED) |
| SubscriptionPlanDto | planCode, planName, planLimits (a map such as maxBranches, maxUsers, maxResidents, maxStorageMb; the keys are fixed when the plans are designed), includedModules[], graceDays, readOnlyDays, isActive, tenantCount |
| TenantSubscriptionDto | tenantId, tenantCode, planId, planCode, startDate, expiryDate, subscriptionStatus (Activated, Expired or Suspended), invoiceNumber?, invoiceDate?, invoiceAmount?, daysRemaining |
| OwnSubscriptionDto | plan {code, name}, startDate, expiryDate, subscriptionStatus, daysRemaining, accessMode (Full, Grace, ReadOnly or Blocked), graceEndsOn?, readOnlyEndsOn?, limits[] each key, limit, used, enabledModules[] |
| TenantUsageDto | tenantId, from, to, loginCount, activeUsers, moduleUsage[] {moduleCode, count}, staffActivityCount, featureAdoption[], healthScore? (computed by the roll-up job; the formula comes with the SaaS health dashboard, PRD E8) |

13.2 Tenants

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/tenants | platform.view-tenants | Filters: q (code or name), tenantStatus, planCode, businessMode, expiryBefore, paging | Paged TenantDto | Metadata only; never business data | none |
| GET /api/v1/tenants/{id} | platform.view-tenants | none | TenantDto | none | none |
| POST /api/v1/tenants | platform.provision | TenantProvisionRequest | TenantDto | Idempotency-Key required. One transaction provisions everything: the tenant, its first branch with branch_settings, tenant_settings, copies of the built-in roles, the default chart of accounts with the built-in system ledgers, the Owner user (with a temporary password sent to the Owner through Notifications, never returned to the caller), the first academic session if given, and the subscription. If any part fails nothing is saved. The code platform is reserved (SUB-004); codes are unique (SUB-001); the plan must be active (SUB-002); dates valid (SUB-003) | TenantCreated (audit Yes, Platform); SubscriptionActivated (audit Yes, Platform) |
| PATCH /api/v1/tenants/{id} | platform.manage-tenants | tenantName?, defaultPrivacyMode? | TenantDto | If-Match. The code and the business mode cannot be changed here | audit No |
| POST /api/v1/tenants/{id}/suspend | platform.suspend-tenants | reason* | TenantDto (Suspended) | From Active only (SUB-008). Data stays untouched. Sign-in and token refresh are refused at once (AUTH-004), and existing access tokens stop working through the tenant flag (AAS 3.3); a background job then revokes the session rows. The Owner is notified | TenantSuspended (audit Yes, R, Platform) |
| POST /api/v1/tenants/{id}/reactivate | platform.suspend-tenants | reason* | TenantDto (Active) | From Suspended only. Needs a subscription that is not Expired (SUB-005) | TenantReactivated (audit Yes, R, Platform) |

There is no endpoint to delete a tenant. A tenant that leaves is suspended, and a data export is made through the System section.

13.3 Subscription Plans

Plans are the commercial definition (Basic, Pro, Enterprise). Changing a plan never deletes a tenant's data; if a tenant is over a reduced limit, only creating more of that item is refused.

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/subscription-plans | platform.view-plans | isActive? | SubscriptionPlanDto[] | none | none |
| GET /api/v1/subscription-plans/{id} | platform.view-plans | none | SubscriptionPlanDto | none | none |
| POST /api/v1/subscription-plans | platform.manage-plans | planCode*, planName*, planLimits*, includedModules*, graceDays? (default 0), readOnlyDays? (default 0) | SubscriptionPlanDto | Unique code | audit No (recorded as a platform update) |
| PATCH /api/v1/subscription-plans/{id} | platform.manage-plans | planName?, planLimits?, includedModules?, graceDays?, readOnlyDays? | SubscriptionPlanDto | If-Match. Applies to every tenant on the plan from the next check | audit No (recorded as a platform update) |
| POST /api/v1/subscription-plans/{id}/retire | platform.manage-plans | reason* | SubscriptionPlanDto (isActive false) | Tenants already on it keep it; nobody can be moved onto it (SUB-002) | audit No (recorded as a platform update) |

13.4 Tenant Subscriptions and Invoices (Phase 1: Manual Billing)

Billing is manual in Phase 1: the Super Admin activates the plan, sets the expiry and issues the invoice (AAS decision). A subscription is Activated, Expired or Suspended. Suspended follows the tenant: it is set when the tenant is suspended and returns to Activated on reactivation if the expiry has not passed.

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/tenant-subscriptions | platform.view-subscriptions | Filters: tenantId, subscriptionStatus, planId, expiryBefore, paging | Paged TenantSubscriptionDto | none | none |
| GET /api/v1/tenant-subscriptions/{id} | platform.view-subscriptions | none | TenantSubscriptionDto | none | none |
| POST /api/v1/tenant-subscriptions | platform.manage-subscriptions | tenantId*, planId*, startDate*, expiryDate* | TenantSubscriptionDto (Activated) | Idempotency-Key required. A tenant has one Activated subscription (SUB-006). The start date is today or earlier and the expiry after the start (SUB-003). The plan must be active (SUB-002) | SubscriptionActivated (audit Yes, Platform) |
| POST /api/v1/tenant-subscriptions/{id}/set-expiry | platform.manage-subscriptions | expiryDate*, reason? | TenantSubscriptionDto | If-Match. A new future expiry on an Expired subscription renews it to Activated, if the tenant has no other Activated one | SubscriptionExpiryChanged (audit Yes, Platform) |
| POST /api/v1/tenant-subscriptions/{id}/change-plan | platform.manage-subscriptions | planId*, reason? | TenantSubscriptionDto | If-Match. A move to a smaller plan is refused while the tenant's usage exceeds its limits (SUB-007). Earlier plans are kept in the audit log | PlanChanged (audit Yes, Platform) |
| POST /api/v1/tenant-subscriptions/{id}/issue-invoice | platform.manage-subscriptions | invoiceAmount*, invoiceDate? | TenantSubscriptionDto with invoiceNumber | Idempotency-Key required. The number comes from the SubscriptionInvoice sequence. Only the number, date and amount are stored (gap G-8) | SubscriptionInvoiceGenerated (audit Yes, Platform) |
| GET /api/v1/tenant-subscriptions/{id}/invoice-link | platform.view-subscriptions | none | { url, expiresAt } | Short-lived link to the generated invoice document | none |
| GET /api/v1/subscription | subscription.view (Owner) | none | OwnSubscriptionDto | The caller's own tenant only; shows plan, expiry, limits and current use | none |

Expiry itself is not an endpoint. A daily job moves a subscription past its expiry to Expired and raises SubscriptionExpired. The tenant's access then follows its plan's grace settings (days are Open Item #14):

| Access mode | When | What is allowed |
| Full | Until the expiry date | Everything the role allows |
| Grace | For graceDays after expiry | Everything, with warnings to the Owner |
| ReadOnly | For readOnlyDays after the grace days | Reads, sign-in and sign-out only; any other request is refused with SUB-009 |
| Blocked | After both periods | The job suspends the tenant (TenantSuspended, reason "Subscription expired", actor System); sign-in answers AUTH-005 |

Both day counts are 0 until the business sets them, which means access is Blocked at expiry. The mode is returned in the login response and in GET /subscription.

13.5 Tenant Usage

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/tenants/{id}/usage | platform.view-usage | from?, to? | TenantUsageDto | Aggregates only, from usage_metrics; no names or business data | none |

Default roles: Super Admin holds every platform.* policy except those it is not given by design (none of them touches business data); Owner holds subscription.view; no other tenant role holds any of these.

Transaction boundaries (Section 13)

| Class | Endpoints |
| T0 | All GET endpoints |
| T2 | PATCH /tenants/{id}, plan create, edit and retire, set-expiry, change-plan, issue-invoice, POST /tenant-subscriptions |
| T3 | suspend and reactivate (tenant status, subscription status and the tenant flag in the same transaction) |
| T5 | POST /tenants is one all-or-nothing transaction across tenant, branch, roles, ledgers, Owner user and subscription (not per item) |

---

Section 14: Support Access APIs

Module: Platform and Subscriptions (support). Table: support_access_requests. This section protects tenant data from the platform itself. It follows AAS 3.6.

How access works

| Mode | How access is obtained | What the platform user can do |
| MASKED (default) | No request. Only the diagnostics endpoint (14.4) | See counts, statuses and health of a tenant; no names, numbers or documents |
| FULL | A request with a reason; granted at once and the Owner is notified | Read tenant data, unmasked, for the grant's duration |
| APPROVAL | A request with a reason; the tenant's Owner must approve | The same, after approval |

Rules that apply to every grant

1. Read-only. A grant never allows a write. Any call other than GET under a grant is refused (SUP-005).
2. Time-boxed. A grant has an end time (working proposal: 4 hours, at most 8) and stops working by itself; the requester, the Owner or a platform administrator can close it earlier.
3. Scoped to one tenant and one requester.
4. Secrets are never shown: password hashes, tokens, signing keys. Document files cannot be downloaded under a grant (SUP-008); their metadata can be read.
5. Every call is logged as the event SupportDataAccessed, with audit scope SupportAccess, invisible to the tenant's audit views.
6. The requester and the approver are always different people, because they belong to different organisations.

Using a grant. The platform user sends the header X-Support-Access-Id: <request id> with a normal GET request to any tenant read endpoint. The server checks that the grant is Approved, not expired, owned by the caller and for the tenant named by the data being read, then runs the read inside that tenant's context with read-only rights. Without a valid grant a platform user gets nothing from a tenant read endpoint (SUP-006).

Audit of reads. Each successful read under a grant raises SupportDataAccessed (audit Yes, retention Support Access, reason inherited from the request, an approved grant required). The audit row records the grant id, the endpoint, the resource ids and the number of records returned, never the data itself. A refused call raises no event.

14.1 DTOs

| DTO | Fields |
| SupportAccessRequestDto | tenantId, tenantCode, privacyMode (FULL or APPROVAL), requestedBy {id, displayName}, approvedBy?, reason, requestStatus (Requested, Approved, Rejected, Expired, Closed), requestedAt, requestedMinutes, approvalDeadlineAt? (APPROVAL only), approvedAt?, expiresAt? (the grant's end), closedAt? |
| SupportApprovalDto | id, requestedByName, privacyMode, reason, requestedMinutes, requestedAt, approvalDeadlineAt?, expiresAt?, requestStatus (what the Owner sees; no other platform data) |
| DiagnosticsDto | tenantId, generatedAt, tenantStatus, subscriptionStatus, branchCount, usersByLoginStatus (counts), customersByType (counts), activeAdmissions (count), lastLoginAt?, failedJobsLast24h[] {job, count}, outboxBacklog, notificationFailuresLast24h, lastBackup {completedAt, result}, errorRateLast24h, storageUsedMb |

14.2 Platform Side: Requests and Grants

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| POST /api/v1/support-access-requests | support.request | tenantId*, privacyMode* (FULL or APPROVAL), reason*, durationMinutes? (default 240, at most 480) | SupportAccessRequestDto | Idempotency-Key required. The reason must be meaningful (at least 20 characters, SUP-001). MASKED needs no request (SUP-007). One open request per requester and tenant (SUP-002). FULL is Approved at once with an end time and the Owner is notified. APPROVAL is Requested and the Owner is asked; if nobody answers by approvalDeadlineAt (24 hours after the request, working proposal) it becomes Expired | SupportAccessRequested (audit Yes, R, scope SupportAccess); FULL also raises SupportAccessApproved with no approver (audit Yes) |
| GET /api/v1/support-access-requests | support.view | Filters: tenantId, requestedBy, requestStatus, privacyMode, from, to, paging | Paged SupportAccessRequestDto | none | none |
| GET /api/v1/support-access-requests/{id} | support.view | none | SupportAccessRequestDto | none | none |
| POST /api/v1/support-access-requests/{id}/close | support.request (the requester) or support.manage | note? | SupportAccessRequestDto (Closed) | From Requested (withdraws it) or Approved (ends it). Others: SUP-003 | SupportAccessClosed (audit Yes, scope SupportAccess) |

The change to Expired is made by a background job (SupportAccessExpired, audit Yes), never by an endpoint.

14.3 Tenant Side: Approval by the Owner

The tenant never reads support_access_requests directly (it is platform-only, DDS 5.2). These endpoints are a narrow window onto the rows for the caller's own tenant, run by a dedicated support service with the minimum rights; they return only the fields of SupportApprovalDto.

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/support-approvals | support.approve | requestStatus?, paging | Paged SupportApprovalDto | Only requests for the caller's tenant; includes past and active ones so the Owner can see who had access and when | none |
| POST /api/v1/support-approvals/{id}/approve | support.approve | comment? | SupportApprovalDto (Approved) | Only an APPROVAL request still in Requested (SUP-003), not past its deadline (SUP-004). Sets the end time from the requested duration | SupportAccessApproved (audit Yes, A Owner, scope SupportAccess) |
| POST /api/v1/support-approvals/{id}/reject | support.approve | reason* | SupportApprovalDto (Rejected) | Only from Requested | SupportAccessRejected (audit Yes, R, A Owner, scope SupportAccess) |
| POST /api/v1/support-approvals/{id}/revoke | support.approve | reason? | SupportApprovalDto (Closed) | Ends an Approved grant early, for either mode | SupportAccessClosed (audit Yes, scope SupportAccess) |

14.4 Masked Diagnostics

| Endpoint | Policy | Request | Response | Validation and rules | Events and audit |
| GET /api/v1/tenants/{id}/diagnostics | platform.diagnostics | none | DiagnosticsDto | Counts and health only. It contains no name, mobile number, document reference or amount. No request or grant is needed | none (a diagnostics view is logged as ordinary platform access) |

Default roles: Super Admin holds support.request, support.view, support.manage and platform.diagnostics; the tenant's Owner holds support.approve; no other role holds any of these.

Transaction boundaries (Section 14)

| Class | Endpoints |
| T0 | All GET endpoints, and every read made under a grant (each read also writes its SupportAccess audit row) |
| T2 | POST /support-access-requests, close, approve, reject and revoke |

---

Section 16: Error Codes

Format: <MODULE>-<number>. Numbers are never reused or renumbered; a missing number is reserved. This section extends the HTTP table of Part 3.3 with 413 (file too large) and 428 (a required If-Match or precondition is missing).

16.1 General (GEN)

| Code | HTTP | Name | Meaning |
| GEN-001 | 400 | ValidationFailed | One or more fields are invalid; details lists them |
| GEN-002 | 400 | MalformedRequest | The body is not valid JSON or a required header is malformed |
| GEN-003 | 404 | NotFound | The record does not exist or is not visible to this tenant |
| GEN-004 | 403 | Forbidden | The role, scope or Owner-only rule does not allow this |
| GEN-005 | 401 | Unauthorized | Not signed in, or the session is not valid |
| GEN-006 | 409 | VersionConflict | The record changed after it was read; reload and retry |
| GEN-007 | 409 | IdempotencyKeyReused | The key was used before with a different request |
| GEN-008 | 422 | ReasonRequired | A mandatory reason is missing |
| GEN-009 | 403 | ModuleHidden | The module is hidden by the business mode or plan |
| GEN-010 | 429 | RateLimited | Too many requests; see Retry-After |
| GEN-011 | 422 | PeriodLocked | The date falls in a closed day, month or year |
| GEN-012 | 422 | SelfApprovalNotAllowed | The approver is the requester |
| GEN-013 | 428 | PreconditionRequired | If-Match is required and was not sent |
| GEN-014 | 400 | IdempotencyKeyRequired | The endpoint needs an Idempotency-Key |
| GEN-015 | 403 | BranchNotAllowed | The X-Branch-Id is not one of the user's branches |

16.2 Authentication and Users (AUTH, USR)

| Code | HTTP | Name | Meaning |
| AUTH-001 | 401 | InvalidCredentials | Tenant code, username or password is wrong |
| AUTH-002 | 403 | AccountLocked | The user is locked; the Owner must unlock |
| AUTH-003 | 403 | AccountExited | The user has exited and cannot sign in |
| AUTH-004 | 403 | TenantSuspended | The tenant is suspended |
| AUTH-005 | 403 | SubscriptionExpired | The subscription has expired and the grace and read-only periods are over |
| AUTH-006 | 429 | TooManyAttempts | Too many failed sign-ins; wait and retry |
| AUTH-007 | 401 | RefreshTokenInvalid | The refresh token is unknown, expired or revoked |
| AUTH-008 | 401 | RefreshTokenReused | A used token was presented again; all sessions of the family are revoked |
| AUTH-009 | 401 | SessionRevoked | The session was ended |
| AUTH-010 | 422 | PasswordPolicyViolation | The new password does not meet the policy |
| AUTH-011 | 422 | CurrentPasswordIncorrect | The current password is wrong |
| AUTH-012 | 403 | PasswordChangeRequired | The user must change the password first |
| AUTH-013 | 422 | ResetTokenInvalid | The reset token is invalid, used or expired |
| USR-001 | 409 | UsernameTaken | The username exists in this tenant |
| USR-002 | 422 | BuiltInRoleProtected | A built-in role cannot be changed this way |
| USR-003 | 422 | OwnerRoleFixed | The Owner role's permissions are fixed |
| USR-004 | 422 | LastOwnerProtected | The last Owner cannot be removed or demoted |
| USR-005 | 422 | OwnerOnlyActionInCustomRole | A custom role cannot hold an Owner-only action |
| USR-006 | 422 | RoleUserTypeMismatch | The role does not fit the user type |
| USR-007 | 422 | RoleInUse | Users still hold the role |

16.3 Property (PRP) and Admissions (ADM)

| Code | HTTP | Name | Meaning |
| PRP-001 | 409 | CodeAlreadyExists | The code is used in this scope |
| PRP-002 | 422 | GenderLockConflict | The lock contradicts a parent lock or current occupants |
| PRP-003 | 422 | CapacityExceeded | The room's capacity would be exceeded |
| PRP-004 | 422 | FlatModeConflict | Flats are not allowed with flat mode off, or exist when switching it off |
| PRP-005 | 409 | BedNotAvailable | The bed was taken or changed by someone else |
| PRP-006 | 422 | InvalidBedTransition | The bed state does not allow this action |
| PRP-007 | 422 | StructureInUse | Beds below are reserved, occupied or in notice |
| PRP-008 | 422 | HandoverNotAllowed | The bed is not waiting for inspection |
| PRP-009 | 422 | GenderMismatch | The customer's gender does not match the lock |
| PRP-010 | 422 | BranchInUse | The branch has live beds |
| PRP-011 | 422 | GeneratorLimitExceeded | The structure request is too large or inconsistent |
| PRP-012 | 422 | PlanLimitReached | The plan does not allow more branches |
| ADM-002 | 422 | InvalidAdmissionStatus | The admission's status does not allow this action |
| ADM-005 | 422 | SessionNotOpen | The academic session is not Planned or Active |
| ADM-006 | 422 | SessionLocked | The session is Locked |
| ADM-007 | 409 | ActiveSessionExists | Another session is already Active |
| ADM-008 | 422 | DuesOutstanding | Fee dues remain unadjusted |
| ADM-009 | 422 | DepositNotSettled | The security deposit is not settled |
| ADM-010 | 422 | PrimaryGuardianRequired | A resident needs exactly one primary guardian |
| ADM-011 | 422 | DocumentTypeNotAllowed | The file type or document type is not allowed |
| ADM-012 | 413 | FileTooLarge | The file exceeds the size limit |
| ADM-013 | 422 | BranchTransferBlocked | Ledger clearance or the destination bed is not ready |
| ADM-014 | 422 | InvalidCustomerTypeChange | The change of type is not allowed |
| ADM-016 | 422 | ConsentRequired | A required consent is not Active |

16.4 Attendance (ATT), Fees (FEE) and Accounting (ACC)

| Code | HTTP | Name | Meaning |
| ATT-001 | 422 | EventTimeInFuture | The event time is in the future |
| ATT-002 | 422 | InvalidLeaveStatus | The leave's status does not allow this action |
| ATT-003 | 422 | GuardianAuthorizationMissing | The primary guardian's authorization is not on record |
| ATT-004 | 422 | ReturnBeforeOut | The return time is before the out time |
| ATT-005 | 422 | NotOut | The student is not out |
| ATT-006 | 422 | NotAResident | The customer has no live admission |
| FEE-001 | 422 | InstallmentNotPayable | The installment is not open for payment |
| FEE-002 | 422 | AmountExceedsBalance | The amount is more than the balance |
| FEE-003 | 422 | DiscountExceedsInstallment | The discount is more than the installment |
| FEE-004 | 409 | OpenDiscountRequestExists | An open request exists for this installment |
| FEE-005 | 422 | WaiverExceedsPenalty | The waiver is more than the penalty |
| FEE-006 | 422 | InvalidDepositStatus | The deposit's status does not allow this action |
| FEE-007 | 422 | DeductionsExceedDeposit | The deductions are more than the deposit |
| FEE-008 | 422 | RefundNotAvailable | There is no calculated refund to pay |
| FEE-009 | 409 | InstallmentsAlreadyGenerated | Installments exist for this admission |
| FEE-010 | 422 | InvalidChequeStatus | The cheque's status does not allow this action |
| FEE-011 | 409 | ChequeAlreadyRegistered | The cheque number exists for this bank |
| FEE-012 | 409 | DepositAlreadyExists | The admission already has a deposit |
| FEE-013 | 422 | ScheduleTotalMismatch | The installments do not add up to the total |
| FEE-014 | 422 | SessionNotOpenForFees | The session does not allow new fees |
| ACC-001 | 422 | VoucherNotBalanced | Debit and credit totals differ |
| ACC-002 | 422 | LedgerInactive | A ledger on the voucher is inactive |
| ACC-003 | 422 | InvalidEntryLines | Fewer than two lines, or a line with no or both amounts |
| ACC-004 | 422 | VoucherNotCancellable | The voucher cannot be cancelled; reverse it instead |
| ACC-005 | 422 | AlreadyReversed | The voucher was already reversed |
| ACC-006 | 422 | PeriodAlreadyClosed | The period is already closed |
| ACC-007 | 422 | PeriodNotClosed | The period is not closed |
| ACC-008 | 422 | HeadInUse | A system head or a head in use cannot be changed this way |
| ACC-009 | 422 | LedgerHasEntries | The ledger has entries, so this change is not allowed |
| ACC-010 | 422 | SystemLedgerProtected | A built-in system ledger cannot be changed, deactivated or moved |

16.5 Subscriptions (SUB) and Support Access (SUP)

| Code | HTTP | Name | Meaning |
| SUB-001 | 409 | TenantCodeTaken | The tenant code is already used |
| SUB-002 | 422 | PlanNotAvailable | The plan is retired or inactive |
| SUB-003 | 422 | InvalidSubscriptionDates | The start is in the future or the expiry is not after the start |
| SUB-004 | 422 | ReservedTenantCode | The code is reserved for the platform |
| SUB-005 | 422 | SubscriptionRequired | The tenant has no subscription that allows this |
| SUB-006 | 409 | ActiveSubscriptionExists | The tenant already has an Activated subscription |
| SUB-007 | 422 | UsageExceedsPlan | The tenant's current use is above the limits of the new plan |
| SUB-008 | 422 | InvalidTenantStatus | The tenant's status does not allow this action |
| SUP-001 | 422 | ReasonTooShort | The reason is too short to be meaningful |
| SUP-002 | 409 | OpenRequestExists | The requester already has an open request for this tenant |
| SUP-003 | 422 | InvalidRequestStatus | The request's status does not allow this action |
| SUP-004 | 422 | RequestExpired | The approval deadline has passed |
| SUP-005 | 403 | SupportAccessReadOnly | A grant allows reading only |
| SUP-006 | 403 | SupportAccessNotActive | The grant is missing, not approved, expired, closed or not the caller's |
| SUP-007 | 422 | ModeNotRequestable | MASKED access needs no request |
| SUP-008 | 403 | DocumentDownloadNotAllowed | Document files cannot be downloaded under a support grant |
| SUB-009 | 403 | ReadOnlyMode | The subscription has expired and the tenant is in its read-only period; only reads, sign-in and sign-out are allowed |

16.6 Visitors (VIS) and Incidents (INC)

| Code | HTTP | Name | Meaning |
| VIS-001 | 422 | AlreadyCheckedOut | The visitor has already left |
| VIS-002 | 422 | ExitBeforeEntry | The exit time is before the entry time |
| VIS-003 | 422 | StudentNotInBranch | The linked student is not a resident of this branch |
| VIS-004 | 422 | EntryTimeInFuture | The entry time is in the future |
| INC-001 | 422 | InvalidIncidentStatus | The incident's status does not allow this action |
| INC-002 | 422 | FineNotFlagged | A fine can be posted only on an incident flagged for a fine |
| INC-003 | 422 | InvalidFineAmount | The fine amount is missing, zero or not allowed |
| INC-004 | 422 | SettleByDeposit | A fine to be settled from the deposit is settled through the deposit deductions |
| INC-005 | 422 | IncidentTimeInFuture | The incident time is in the future |

16.7 Meals (MEL), Delivery (DLV), Inventory (INV) and Vendors (VND)

| Code | HTTP | Name | Meaning |
| MEL-001 | 422 | EffectiveDateInPast | A plan change must start tomorrow or later |
| MEL-002 | 422 | InvalidSlotSet | A plan needs at least one slot and no repeats |
| MEL-003 | 422 | PlanInUse | Customers still use the plan |
| MEL-004 | 409 | OverlappingPlanPeriod | The customer already has a plan for those dates |
| MEL-005 | 422 | InvalidMealStatus | The meal's status does not allow this action |
| MEL-006 | 422 | ExtraPlateNotAllowed | The meal or the leave is not in a state that allows an extra plate |
| DLV-001 | 422 | InvalidDeliveryStatus | The delivery's status does not allow this action |
| DLV-002 | 422 | InvalidContainerCount | The container count must be above zero |
| INV-001 | 422 | QuantityNotEditable | Stock quantity changes only through stock transactions |
| INV-002 | 422 | InsufficientStock | The result would be below zero |
| INV-003 | 422 | UnitLocked | The unit cannot change after transactions exist |
| INV-004 | 422 | StockNotZero | Only an item at zero can be deactivated |
| INV-005 | 422 | InvalidQuantity | The quantity must be above zero |
| INV-006 | 422 | DestinationItemMissing | The destination branch has no item with this code |
| INV-007 | 422 | ReturnExceedsPurchase | More than the purchased quantity still in stock |
| INV-008 | 422 | SameBranchTransfer | Source and destination are the same branch |
| INV-009 | 409 | ItemCodeExists | The item code exists in this branch |
| VND-001 | 409 | VendorCodeExists | The vendor code exists |
| VND-003 | 422 | VendorInactive | The vendor is inactive |

16.8 Staff (STF)

| Code | HTTP | Name | Meaning |
| STF-001 | 422 | InvalidStaffStatus | The staff member's status does not allow this action |
| STF-002 | 422 | AutoLockNeedsLogin | The auto-lock setting applies only to staff with a login |
| STF-003 | 409 | LoginAlreadyExists | The staff member already has a login |
| STF-004 | 422 | AttendanceDateInvalid | The date is in the future, before joining or after exit |
| STF-005 | 422 | AlreadyExited | The staff member has exited; nothing more can be changed |
| STF-006 | 422 | DutyScopeNotAllowed | The duty scope has an Owner-only action, or something the delegating staff member does not hold |
| STF-007 | 422 | HandoverStatusInvalid | The staff member is not on leave, or already has an active handover |
| STF-008 | 422 | DelegateNeedsLogin | The delegate needs a login to receive permissions |
| STF-009 | 422 | FloorOutsideBranch | A floor does not belong to the staff member's branch |
| STF-010 | 422 | NotAutoLocked | The staff member is not in the AutoLocked status |
| STF-011 | 422 | HandoverDatesInvalid | The end date is before the start date |

Codes of the later sections (meals, delivery, inventory, CRM, workflow, notifications, system, sync) are added when those sections are written.

---

8. Gaps Found While Writing the Pilot Sections

These items surfaced while writing the endpoints. Six are closed by Amendment 1 to the PRD appendices and the DDS (December 2026); the seventh is escalated as a chartered accountant's decision (Open Item #13). None changes the architecture.

| # | Gap | Resolution | Status |
| G-1 | No table for password-reset tokens or one-time codes | New table password_reset_tokens (DDS 7.1.20) | Closed |
| G-2 | Missing events | Appendix M and N gain PasswordResetRequested, PasswordResetCompleted, UserPasswordResetByAdmin, ManualUserLocked, ManualUserUnlocked | Closed |
| G-3 | No status for a pending, rejected or cancelled leave request | Two layers: leave_approval_status_enum (Requested, Approved, Rejected, Cancelled) and leave_status_enum, empty until Approved | Closed |
| G-4 | No enum for how a payment is made | payment_mode_enum (Cash, BankTransfer, Upi, Cheque, Card) and vouchers.payment_mode | Closed |
| G-5 | No evening return time, so Late cannot be computed | branch_settings.evening_return_cutoff_time | Closed |
| G-6 | Nothing says which ledger is Cash, Fee Income, Deposit Liability and so on | system_ledger_role_enum, ledgers.system_role and the built-in system ledgers (DDS 7.1.21) | Closed |
| G-7 | The PRD does not say when a fee becomes revenue | Open Item #13: Accounting Policy Decision Required Before Build. Recommended: accrual, with a receivable booked when an installment is generated | Escalated to the chartered accountant |

Gaps found in Sections 13 and 14 (handled by Amendment 2, December 2026)

| # | Gap | Resolution | Status |
| G-8 | Subscription invoice contents (GST, line items, payment tracking) are not defined | Not a schema gap. It belongs to the accounting policy discussion of Open Item #13; until then an invoice carries only a number, a date and an amount | Reclassified with Open Item #13 |
| G-9 | The PRD does not say what happens after a subscription expires | Concept adopted: Grace, then Read Only, then Suspended. Plans gain grace_days and read_only_days (default 0); the API returns accessMode; new error SUB-009. The number of days is Open Item #14 | Closed in structure; days open |
| G-10 | No event for each read under a support grant | New event SupportDataAccessed in Appendix M and N (audit Yes, retention Support Access) | Closed |
| G-11 | No column for the requested duration or the approval deadline | New columns requested_minutes and approval_deadline_at in support_access_requests; expires_at is the grant's end time | Closed |

Gaps found in Section 5, visitors and incidents (handled by Amendment 3, December 2026)

| # | Gap | Resolution | Status |
| G-12 | The incident lifecycle had two transitions with no event | IncidentReviewStarted and IncidentClosed added to Appendix M and N | Closed |
| G-13 | No table for assets and default fine rules | Recorded as a DDS future design consideration (assets, asset_tags, default_fine_rules); the Warden types the suggested fine | Future enhancement |

Gaps found in Section 6, meals, delivery and inventory (handled by Amendment 4, December 2026)

| # | Gap | Resolution | Status |
| G-14 | No event for a meal plan being assigned, changed or ended | MealPlanChanged added to Appendix M and N (audit Yes, retention Operational) | Closed |
| G-15 | The meal state machine had no move from Missed to Reactivated | Added to PRD C2 row 4 for an approved extra plate | Closed |
| G-16 | No school or college and no class or batch on the customer | customers gains education_institution_name, education_level and class_or_batch; no new table | Closed |
| G-17 | No delivered or returned container count | container_deliveries gains delivered_quantity and returned_quantity; container_count is the expected quantity | Closed |
| G-18 | No built-in stock, ration expense or vendor payable ledger | StockInHand, RationExpense and VendorPayable added to the system ledgers | Closed |
| G-19 | Stock valuation method and daily cost journal not defined | Weighted average recommended; stock_items.average_cost_amount; the daily ration-cost job is added to AAS 5.6; the method is Open Item #15 | Open as a policy decision (Open Item #15) |

Gaps found in Section 9, staff (open, for Amendment 5)

| # | Gap | Affects | Proposed amendment |
| G-20 | Staff leave dates (start, expected return, actual return) are not stored; only the status OnLeave and the handover dates exist | Section 9.5 | A staff_leaves table, or leave columns on staff |
| G-21 | No event for the end of a staff leave (OnLeave back to Active) | Section 9.5 | Add StaffLeaveEnded to Appendix M and N (audit Conditional, like StaffLeaveStarted) |

9. Still To Write in Phase 2

The pilot sections above are complete except the items listed here. The remaining sections follow, in this order.

| Order | Section | Notes |
| 1 | 4 (rest): maintenance tickets | Same pattern as 4.3 and 4.5 |
| 2 | 5 (rest): visitors and incidents | Written (December 2026) |
| 3 | 6: Meals, Delivery and Inventory | Written (December 2026) |
| 4 | 9 (rest): staff, staff attendance, handovers | Written (December 2026) |
| 5 | 8 (rest): reports | Trial balance, ledger statement, profit and loss, day book |
| 6 | 13, 14: subscriptions, tenants and support access | Written (December 2026) |
| 7 | 10, 11, 12: CRM, workflow, notifications |  |
| 8 | 15: system endpoints | Audit log, search, analytics, exports, imports, backups, restore requests, tenant settings |
| 9 | 17: offline synchronization | Needs the device-identity decision of Part 6.2 |
| 10 | OpenAPI contract | Generated from the approved text (Phase 3) |

10. Confirmations Still Needed From Part 6

The outline was approved. These points were approved with one clarification each:

- P4 (X-Branch-Id) is approved as a scope selector only; authorization always comes from the token, the role, the branch scope and the floor scope (Part 3.5).
- Transaction boundary was added to the endpoint template (Part 4) and to every section as a summary table (Part 3.10).
- Sprint 7 is redefined as Fees plus a minimal Accounting foundation (Part 6.2 and Section 8).

P1 to P3 and P5 to P8 stand as proposed.

11. Amendment 12: Hostel Time Zone (December 2026)

Status: implemented and merged (PR #7). Business decision approved by Raj. This section describes the APIs as implemented, under /api. The /api/v1 paths and policy names elsewhere in this document remain the target design and are not implemented by this amendment.

The time zone belongs to the Hostel. timeZone is removed from BranchSettingsDto.

| Endpoint | Roles | Time zone behaviour |
| POST /api/Hostel | SUPER_ADMIN | timeZone? ; omitted means Asia/Kolkata |
| PUT /api/Hostel/{id} | SUPER_ADMIN, ADMIN | timeZone? ; omitted keeps the stored value; a change is audited and affects new records only |
| GET /api/Hostel, GET /api/Hostel/{id} | SUPER_ADMIN, ADMIN, ACCOUNTANT, WARDEN | Response includes timeZone |

Validation: timeZone is an exact IANA name of at most 64 characters. An invalid value returns 400.

Attendance dates (roles SUPER_ADMIN, ADMIN, WARDEN):

| Endpoint | Behaviour |
| POST /api/Attendance/mark | The server sets the date to today in the student's Hostel time zone. 409 if the Branch has no active Hostel, or if the student already has a record for that date |
| GET /api/Attendance/date/{date} | Accepts a date with or without a time or offset and uses the calendar date as written; 400 if invalid |
| GET /api/Attendance/analytics/range | fromDate and toDate are required, read the same way; 400 if fromDate is after toDate |
| GET /api/Attendance/analytics/monthly | month? and year? ; defaults come from the tenant's single active Hostel zone, otherwise Asia/Kolkata |

No endpoint corrects or deletes an attendance record (pending).
