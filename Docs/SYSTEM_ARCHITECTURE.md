# System Architecture Specification
## Maa Chhatralaya Management Software (SaaS-Ready)

- **Version:** 1.0 (with Future v1.1 Enhancements Included)
- **Status:** Freeze Baseline (Phase 2)
- **Based On:** `Docs/PRD.md`, `Docs/SRS.md` (`v1.3`), `Docs/ERD.md` (`v1.2`), `Docs/SCHEMA.sql` (`v1.5`), `Docs/API_BLUEPRINT.md` (`v1.0`)
- **Primary Reference Model:** Maa Chhatralaya (~100–108 students, 3 floors, 6 flats, 24 rooms, school timing 8:30 AM–4:30 PM, 4-time meals + lunch/container/tiffin delivery)

---

## 1. Technology Stack (Freeze)

### Frontend
- **Framework & Language:** Next.js (React), TypeScript
- **Styling & UX:** Tailwind CSS, Responsive Design, PWA Ready
- **Multi-Client Compatibility:** Web, Mobile Browser, Tablet, and Desktop
- **Rationale:** Single responsive codebase supporting role-based workflows across desktop and mobile/PWA views (Owner, Accountant, Warden, Cook, Security, Delivery Runner, and Parent/Student Portal) without duplicating UI logic.

### Backend
- **Framework:** ASP.NET Core 9
- **Architecture Pattern:** Clean Architecture, REST APIs, JWT Authentication, Swagger/OpenAPI
- **Rationale:** High throughput, strong type safety, strict tenant/role enforcement, enterprise support, and long-term maintainability.

### Database
- **Engine:** PostgreSQL 16+
- **Key Capabilities:** Row-Level Security (RLS), JSONB, Table Partitioning (for high-volume logs), Database Triggers, and Stored Procedures/Functions.

---

## 2. Deployment Architecture

```text
Internet
  │
  ▼
Cloudflare (Optional: WAF, DDoS Protection, DNS, Edge Caching)
  │
  ▼
Azure App Service (ASP.NET Core 9 API & Web Hosting)
  │
  ├──► Redis Cache (Future v1.1: Dashboard, Bed Statistics, Tenant Settings, Session Lookups)
  ├──► PostgreSQL 16+ (Primary Relational, RLS, Double-Entry Ledger & Audit Store)
  └──► Azure Blob Storage (Documents, IDs, Medical Certificates, Receipts, Incident Photos)
```

---

## 3. Authentication & Session Flow

```text
Login (POST /api/v1/auth/login)
  │
  ▼
Credential, Account Lock & Tenant Verification
  ├──► Failure ──► Record in login_audit (is_success = FALSE)
  └──► Success
        ├──► Issue JWT Access Token + Refresh Token
        ├──► Persist active session in user_sessions
        └──► Record success in login_audit (is_success = TRUE)
```

- **Token Lifecycle:** Short-lived JWT Access Token paired with Refresh Token rotation (`POST /api/v1/auth/refresh`), session revocation (`DELETE /api/v1/auth/sessions/{sessionId}`), and multi-session enforcement (`concurrent_sessions_allowed`).
- **Staff Exit & Inactivity Lock:** Immediate access block on staff exit/offboarding and configurable consecutive absence auto-lock for login-enabled accounts, plus owner-governed temporary leave handover with automatic privilege reversion on return.

---

## 4. File Storage Architecture

- **Blob Storage (`Azure Blob Storage`):** All binary files—including Aadhaar, PAN, School ID, Medical Certificates, Payment/Settlement Receipts, and Incident/Damage photo evidence—are stored in Azure Blob Storage rather than inside PostgreSQL.
- **Database Metadata (`documents`):** PostgreSQL stores `document_id`, `customer_id`, `document_type`, `file_url`, `version_number`, `expiry_date`, `uploaded_by_user_id`, and `uploaded_at`.

---

## 5. Notification Architecture

```text
Application Event / Background Job
  │
  ▼
Notification Queue (Template Resolution via notification_templates)
  │
  ├──► SMS Gateway
  ├──► WhatsApp
  └──► Email
        │
        ▼
Notification Logs (notifications: delivery_status & audit history)
```

- Uses versioned templates (`notification_templates`) and tracks delivery lifecycle (`QUEUED`, `SENT`, `DELIVERED`, `FAILED`, `RETRYING`).
- Supports real-time alerts (such as immediate parent leave notification on verified leave/outing entry) as well as scheduled reminders.

---

## 6. Background Jobs & Job Engine

- **Background Job Engine (Future v1.1):** **Hangfire** or **Quartz.NET** for scheduled, recurring, and retryable background execution.
- **Core Automated Jobs:**
  1. **Daily Attendance Summary**
  2. **Meal Headcount & Meal Calculations** (slot-wise, leave auto-deduction, and lunch/container/tiffin route counts)
  3. **Fee Reminder** (upcoming and overdue installments)
  4. **PDC Reminder** (upcoming cheque deposit dates, clearance follow-ups, and bounce alerts)
  5. **Overdue Leave Alert** (students exceeding `expected_return`)
  6. **Notification Retry** (retrying `FAILED` / `RETRYING` messages)
  7. **Backup Validation** (verifying backup integrity and retention compliance)

---

## 7. Caching Layer (Future v1.1)

```text
ASP.NET Core
  │
  ▼
Redis Cache
  │ (Cache Miss / Invalidation)
  ▼
PostgreSQL 16+
```

- **Target Use Cases:**
  - **Dashboard** KPIs and summary widgets
  - **Bed Statistics** (`GET /beds/statistics` and live counts)
  - **Tenant Settings** & business mode/preset configurations
  - **Session Lookups** & fast read-heavy lookups (with explicit invalidation on state/config changes)

---

## 8. Backup & Retention Strategy

- **Daily Incremental:** Continuous/daily incremental backups for rapid point-in-time recovery.
- **Weekly Full Backup:** Full database snapshot every week.
- **Monthly Archive:** Long-term monthly archive copy.
- **Retention Policy:** **90-day retention** on active operational backups (aligned with financial/audit governance requirements).

---

## 9. Security, Governance & Monitoring Architecture

### Security & Tenant Isolation
- **Transport & Identity:** HTTPS Only across all endpoints, JWT Access Tokens, Refresh Tokens, active `user_sessions` tracking, `login_audit`, 2FA readiness, and strong password hashing.
- **Row-Level Security (RLS) & Audit Isolation:** PostgreSQL RLS enforces tenant isolation (`app.current_tenant_id`), while platform support access (`app.is_platform_super_admin`) supports controlled `FULL` / `MASKED` / `APPROVAL` inspection with a logged reason (`SUPPORT_ACCESS`) and isolates `PLATFORM_SUPER_ADMIN` audit logs from tenant audit logs.
- **Append-Only Audit & No Hard Delete:** Immutable audit trail (`audit_logs`) and non-destructive status transitions (`Void` / `Cancelled` / `Reversed`) with mandatory reasons for overrides, waivers, and settlements.

### Monitoring Layer (Future v1.1)
- **Structured Logging:** **Serilog** for structured application, security, and job execution logs.
- **Cloud Telemetry & Alerting:** **Application Insights** and **Azure Monitor** for request tracing, performance metrics, exception alerts, and service health monitoring.