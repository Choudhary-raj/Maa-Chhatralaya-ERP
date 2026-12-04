1. Planning & Docs (Docs/ फ़ोल्डर — तैयार ✅)

डॉक्यूमेंट्स: PRD.md, SRS.md, USER_STORIES.md, ERD.md, SYSTEM_ARCHITECTURE.md, FRONTEND_SCREEN_BLUEPRINT.md, DEVELOPMENT_ROADMAP.md, PROJECT_STRUCTURE.md, SPRINT_01_BACKLOG.md

SQL फ़ाइलें: SCHEMA.sql (मिलान/चलाने के लिए SCHEMA_v1.6_complete-v7.sql), 001_roles.sql से 005_notification_templates.sql, और master_seed.sql

2. Recommended Final Execution Order (बाकी ⏳)

STEP-1: Git Repo (main) + फ़ोल्डर ढांचा (backend/, frontend/, database/, docker/, docs/, .github/) + "Initial project structure" commit

STEP-2: Phase 0 / Phase 4A Setup (PostgreSQL, Docker, Redis, ASP.NET Core, Next.js, Env फ़ाइलें, CI/CD skeleton)

STEP-3: Database Validation (SCHEMA_v1.6_complete-v7.sql → 001–005 → master_seed.sql) + DATABASE_VALIDATION_CHECKLIST.md (Tables, ENUMs, Indexes, Foreign Keys, RLS Policies, FORCE RLS, Materialized Views, Seed Data, Tenant Isolation)

STEP-4: Database Baseline Commit ("Database schema and seed baseline verified")

STEP-5: Solution Scaffolding (MaaChhatralaya.API, Application, Domain, Infrastructure, Persistence, Shared + Next.js 15 App Router, Tailwind, TypeScript)

STEP-6: Sprint-1 Coding (Auth, JWT, Refresh Token, Tenant Context, RBAC, Privacy, Audit)

3. MVP & Post-MVP Build Order (बाकी ⏳)

MVP क्रम: Sprint 1 → Sprint 2 (Property) → Sprint 3 (Admissions) → Sprint 4 (Attendance) → Sprint 7 (Fees) → Maa Chhatralaya MVP Ready ✅

Post-MVP क्रम: Sprint 5 (Kitchen) → Sprint 6 (Delivery) → Sprint 8 (Accounting) → Sprint 9 (Inventory) → Sprint 10 (Analytics) → Sprint 11 (Notifications) → Sprint 12 (SaaS)