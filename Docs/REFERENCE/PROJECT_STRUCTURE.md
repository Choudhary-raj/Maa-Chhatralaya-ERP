# PROJECT_STRUCTURE.md — Maa Chhatralaya Management Software (SaaS-Ready)

* **Version:** 1.0
* **Status:** Execution Baseline
* **Based On:** `PRD.md`, `SCHEMA_v1.6_complete-v7.sql`, `FRONTEND_SCREEN_BLUEPRINT.md`, `DEVELOPMENT_ROADMAP.md`

---

## 1. Architecture Overview

```text
┌─────────────────────────────────────────────┐
│              Next.js 15 Frontend            │
│      (Owner, Warden, Kitchen, Parent)       │
└──────────────────────┬──────────────────────┘
                       │ REST API
                       ▼
┌─────────────────────────────────────────────┐
│             ASP.NET Core API                │
│             (Presentation Layer)            │
└──────────────────────┬──────────────────────┘
                       │
                       ▼
┌─────────────────────────────────────────────┐
│              Application Layer              │
│     Commands / Queries / Services / DTOs    │
└──────────────────────┬──────────────────────┘
                       │
                       ▼
┌─────────────────────────────────────────────┐
│                Domain Layer                 │
│  Entities, Events, Specs, Services, Enums   │
└──────────────────────┬──────────────────────┘
                       │
                       ▼
┌─────────────────────────────────────────────┐
│            Infrastructure Layer             │
│ Email │ SMS │ Blob │ Redis │ Auth │ Jobs  │
└──────────────────────┬──────────────────────┘
                       │
                       ▼
┌─────────────────────────────────────────────┐
│              Persistence Layer              │
│       PostgreSQL + EF Core + RLS + MVs      │
└─────────────────────────────────────────────┘
```

---

## 2. Repository Structure

```text
maa-chhatralaya/
├── backend/
├── frontend/
├── database/
├── docker/
├── docs/
├── scripts/
├── tests/
└── .github/
```

---

## 3. Backend Structure (ASP.NET Core 9 Clean Architecture)

```text
backend/
├── src/
│   ├── MaaChhatralaya.API/
│   ├── MaaChhatralaya.Application/
│   ├── MaaChhatralaya.Domain/
│   ├── MaaChhatralaya.Infrastructure/
│   ├── MaaChhatralaya.Persistence/
│   └── MaaChhatralaya.Shared/
└── tests/
    ├── MaaChhatralaya.UnitTests/
    ├── MaaChhatralaya.IntegrationTests/
    └── MaaChhatralaya.ArchitectureTests/
```

---

## 4. API Layer Structure

```text
MaaChhatralaya.API/
├── Controllers/
├── Middleware/
│   ├── TenantMiddleware
│   ├── PrivacyMiddleware
│   ├── AuditMiddleware
│   └── ExceptionMiddleware
├── Filters/
├── Extensions/
├── HealthChecks/
└── Program.cs
```

---

## 5. Application Layer Structure

```text
MaaChhatralaya.Application/
├── Features/
│   ├── Authentication/
│   ├── Tenants/
│   ├── Users/
│   ├── Roles/
│   ├── Property/
│   ├── Admissions/
│   ├── Customers/
│   ├── Attendance/
│   ├── LeavePasses/
│   ├── Visitors/
│   ├── Meals/
│   ├── Deliveries/
│   ├── Fees/
│   ├── PDC/
│   ├── Deposits/
│   ├── Accounting/
│   ├── Inventory/
│   ├── Notifications/
│   ├── Reports/
│   ├── Analytics/
│   └── Audits/
├── Common/
├── Interfaces/
├── Behaviors/
└── DTOs/
```

---

## 6. Domain Layer Structure

```text
MaaChhatralaya.Domain/
├── Entities/
├── Enums/
├── ValueObjects/
├── Events/
├── Specifications/
├── Services/
├── Exceptions/
└── Constants/
```

---

## 7. Persistence Layer Structure

```text
MaaChhatralaya.Persistence/
├── DbContexts/
├── Configurations/
├── Repositories/
├── Migrations/
├── Seed/
└── SQL/
```

---

## 8. Infrastructure Layer Structure

```text
MaaChhatralaya.Infrastructure/
├── Authentication/
├── Authorization/
├── Email/
├── SMS/
├── WhatsApp/
├── Notifications/
├── BlobStorage/
├── Caching/
├── Logging/
├── BackgroundJobs/
│   ├── NotificationQueue/
│   ├── PdcReminder/
│   ├── FeeReminder/
│   ├── MaterializedViewRefresh/
│   └── NightlyJobs/
└── Reporting/
```

---

## 9. Frontend Structure (Next.js 15)

```text
frontend/
├── src/
│   ├── app/
│   ├── modules/
│   ├── components/
│   ├── services/
│   ├── hooks/
│   ├── store/
│   ├── lib/
│   ├── layouts/
│   ├── contexts/
│   ├── middleware/
│   └── types/
└── public/
```

---

## 10. Module Structure

Dedicated under `frontend/src/modules/` for reusable business components and feature logic:

```text
src/modules/
├── auth/
├── dashboard/
├── admissions/
├── customers/
├── property/
├── attendance/
├── leave/
├── visitors/
├── meals/
├── delivery/
├── fees/
├── pdc/
├── deposits/
├── accounting/
├── inventory/
├── notifications/
├── reports/
├── analytics/
├── branch-transfer/
├── maintenance/
└── audit/
```

---

## 11. Frontend Screen Mapping

* `SCR-001` Login
* `SCR-002` Owner Dashboard
* `SCR-003` Admission Workflow
* `SCR-004` Resident Profile
* `SCR-005` Document Vault
* `SCR-006` Live Bed Map
* `SCR-007` Attendance Console
* `SCR-008` Leave Management
* `SCR-009` Visitor Register
* `SCR-010` Kitchen Console
* `SCR-011` Runner App
* `SCR-012` Fee Console
* `SCR-013` Discount Approval
* `SCR-014` PDC Management
* `SCR-015` Deposit Settlement
* `SCR-016` Accounting Suite
* `SCR-017` Inventory
* `SCR-018` Notification Center
* `SCR-019` Reports Center
* `SCR-020` Audit Inspector
* `SCR-021` Tenant Settings
* `SCR-022` Branch Transfer
* `SCR-023` Maintenance & Incident
* `SCR-024` Analytics Dashboard

---

## 12. Database Structure

```text
database/
├── schema/
│   └── SCHEMA_v1.6_complete-v7.sql
├── seeds/
│   ├── seed_roles.sql
│   ├── seed_permissions.sql
│   ├── seed_chart_of_accounts.sql
│   ├── seed_notification_templates.sql
│   └── seed_data.sql
├── views/
│   ├── mv_dashboard_occupancy.sql
│   ├── mv_meal_counts.sql
│   ├── mv_outstanding_fees.sql
│   └── mv_daily_revenue.sql
└── migrations/
```

---

## 13. Docker Structure

```text
docker/
├── postgres/
├── redis/
├── api/
├── frontend/
└── nginx/
```

**`docker-compose` services:**
* `postgres`
* `redis`
* `api`
* `frontend`
* `nginx`

---

## 14. CI/CD Structure

```text
.github/
└── workflows/
    ├── backend-build.yml
    ├── frontend-build.yml
    ├── test.yml
    ├── security-scan.yml
    └── deployment.yml
```

---

## 15. Environment Files

* `.env.development`
* `.env.staging`
* `.env.production`

---

## 16. Logging & Monitoring

**Logs:**
* Application Logs
* Audit Logs
* API Logs
* Login Audit
* Notification Logs
* Support Access Logs

**Monitoring:**
* Serilog
* OpenTelemetry
* Health Checks
* PostgreSQL Monitoring
* Redis Monitoring

---

## 17. MVP Build Order

```text
Phase 0
  ↓
Phase 4A
  ↓
Sprint 1
  ↓
Sprint 2
  ↓
Sprint 3
  ↓
Sprint 4
  ↓
Sprint 7
```

**Maa Chhatralaya MVP Result:**
* ✅ Multi-Tenant Login
* ✅ Tenant Isolation
* ✅ Property Management
* ✅ Admissions
* ✅ Bed Allocation
* ✅ Attendance
* ✅ Leave Pass
* ✅ Fee Collection
* ✅ Security Deposits

---

## 18. Post MVP Build Order

* Sprint 5 Kitchen
* Sprint 6 Delivery
* Sprint 8 Accounting
* Sprint 9 Inventory
* Sprint 10 Analytics
* Sprint 11 Notifications
* Sprint 12 SaaS Expansion