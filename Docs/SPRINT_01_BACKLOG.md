# SPRINT_01_BACKLOG.md — Maa Chhatralaya Management Software

## Sprint Goal

Sprint 1 का मुख्य उद्देश्य पूरे SaaS Platform की Foundation तैयार करना है।

Sprint 1 के अंत तक:
- ✅ Multi-Tenant Architecture Working
- ✅ Authentication Working
- ✅ JWT + Refresh Token Working
- ✅ Role Based Access Control Working
- ✅ Privacy Engine Working
- ✅ Audit Framework Working
- ✅ Tenant Isolation Working
- ✅ DevOps Foundation Ready

---

## EPIC-01 : DevOps Foundation

### TASK-001 : Create Git Repository Structure
* **Priority:** Critical
* **Deliverables:**
  * `backend/`
  * `frontend/`
  * `database/`
  * `docker/`
  * `docs/`
  * `.github/`
* **Acceptance Criteria:**
  * ✅ Repository Created
  * ✅ Folder Structure Created
  * ✅ README.md Created

### TASK-002 : Configure Branch Strategy
* **Priority:** Critical
* **Branches:**
  * `main`
  * `develop`
  * `feature/*`
* **Acceptance Criteria:**
  * ✅ Branch Policy Defined
  * ✅ Merge Flow Documented

### TASK-003 : Docker Compose Setup
* **Priority:** Critical
* **Services:**
  * `postgres`
  * `redis`
  * `api`
  * `frontend`
* **Acceptance Criteria:**
  * ✅ Docker Compose Runs Successfully
  * ✅ All Containers Healthy

### TASK-004 : Environment Configuration
* **Files:**
  * `.env.development`
  * `.env.staging`
  * `.env.production`
  * `.env.example`
* **Acceptance Criteria:**
  * ✅ Environment Variables Loaded
  * ✅ No Secrets Committed

---

## EPIC-02 : Database Foundation

### TASK-005 : PostgreSQL Setup
* **Priority:** Critical
* **Deliverables:**
  * PostgreSQL 16+
  * Database Created
  * Connection Verified
* **Acceptance Criteria:**
  * ✅ Database Accessible
  * ✅ Health Check Passed

### TASK-006 : Deploy Master Schema
* **Script:**
  * `SCHEMA_v1.6_complete-v7.sql`
* **Acceptance Criteria:**
  * ✅ All Tables Created
  * ✅ ENUMs Created
  * ✅ Indexes Created
  * ✅ Materialized Views Created
  * ✅ RLS Enabled

### TASK-007 : Verify RLS Policies
* **Scope:**
  * Tenant Isolation
  * Platform Admin Isolation
  * Support Access Isolation
* **Acceptance Criteria:**
  * ✅ Tenant A cannot access Tenant B Data
  * ✅ Super Admin Access Verified

---

## EPIC-03 : Backend Solution Setup

### TASK-008 : Create ASP.NET Core Solution Structure
* **Projects:**
  * `API`
  * `Application`
  * `Domain`
  * `Infrastructure`
  * `Persistence`
  * `Shared`
* **Acceptance Criteria:**
  * ✅ Solution Builds Successfully
  * ✅ Project References Correct

### TASK-009 : Dependency Injection Foundation
* **Deliverables:**
  * Application DI
  * Infrastructure DI
  * Persistence DI
* **Acceptance Criteria:**
  * ✅ Application Starts Successfully

---

## EPIC-04 : Tenant Context Engine

### TASK-010 : Tenant Resolution Middleware
* **Responsibilities:**
  * Read Tenant Context
  * Validate Tenant
  * Store Tenant Context
* **Acceptance Criteria:**
  * ✅ Tenant Resolved Per Request

### TASK-011 : PostgreSQL Session Context
* **Set Variables:**
  ```sql
  app.current_tenant_id
  app.is_platform_super_admin
  ```
* **Acceptance Criteria:**
  * ✅ RLS Uses Session Context Correctly

---

## EPIC-05 : Authentication

### TASK-012 : User Login API
* **Endpoint:**
  * `POST /api/auth/login`
* **Acceptance Criteria:**
  * ✅ Valid Login Successful
  * ✅ Invalid Login Rejected

### TASK-013 : JWT Generation
* **Deliverables:**
  * Access Token
  * Claims
  * Tenant Context
* **Acceptance Criteria:**
  * ✅ Token Validated Successfully

### TASK-014 : Refresh Token Framework
* **Table:**
  * `user_sessions`
* **Acceptance Criteria:**
  * ✅ Token Refresh Working
  * ✅ Session Revocation Working

### TASK-015 : Logout API
* **Endpoint:**
  * `POST /api/auth/logout`
* **Acceptance Criteria:**
  * ✅ Session Revoked

---

## EPIC-06 : RBAC Engine

### TASK-016 : Role Management Foundation
* **Tables:**
  * `system_roles`
  * `users`
* **Acceptance Criteria:**
  * ✅ Roles Assigned To Users

### TASK-017 : Permission Framework
* **Example Permissions:**
  * `VIEW_CUSTOMER`
  * `EDIT_CUSTOMER`
  * `APPROVE_DISCOUNT`
  * `VIEW_FINANCE`
* **Acceptance Criteria:**
  * ✅ Permission Checks Working

### TASK-018 : Role Guard Middleware
* **Acceptance Criteria:**
  * ✅ Unauthorized Request Blocked

---

## EPIC-07 : Privacy Engine

### TASK-019 : Privacy Modes
* **Modes:**
  * `FULL`
  * `MASKED`
  * `APPROVAL`
* **Acceptance Criteria:**
  * ✅ Modes Configurable

### TASK-020 : Data Masking Service
* **Examples:**
  * `9876543210` $\rightarrow$ `******3210`
  * `AADHAR` $\rightarrow$ `********1234`
* **Acceptance Criteria:**
  * ✅ Sensitive Data Masked

### TASK-021 : Support Access Request Engine
* **Table:**
  * `support_access_requests`
* **Acceptance Criteria:**
  * ✅ Request Creation Working
  * ✅ Approval Workflow Working

---

## EPIC-08 : Audit Framework

### TASK-022 : Audit Service
* **Capture:**
  * Actor
  * Action
  * Entity
  * Old Value
  * New Value
  * Timestamp
* **Acceptance Criteria:**
  * ✅ Logs Created Automatically

### TASK-023 : Login Audit
* **Table:**
  * `login_audit`
* **Acceptance Criteria:**
  * ✅ Login Success Logged
  * ✅ Login Failure Logged

### TASK-024 : API Request Logging
* **Table:**
  * `api_request_log`
* **Acceptance Criteria:**
  * ✅ All Requests Logged

---

## EPIC-09 : Frontend Foundation

### TASK-025 : Next.js Project Setup
* **Stack:**
  * Next.js 15
  * TypeScript
  * Tailwind CSS
* **Acceptance Criteria:**
  * ✅ Application Runs Successfully

### TASK-026 : Authentication Screens
* **Screen:**
  * `SCR-001` Login
* **Acceptance Criteria:**
  * ✅ Login UI Completed

### TASK-027 : Dashboard Shell
* **Components:**
  * Sidebar
  * Topbar
  * Global Search Placeholder
  * Privacy Indicator
* **Acceptance Criteria:**
  * ✅ Owner Shell Ready

---

## Sprint 1 Exit Criteria

Sprint 1 will be considered COMPLETE only if:
- ✅ PostgreSQL Schema Deployed
- ✅ RLS Verified
- ✅ JWT Authentication Complete
- ✅ Refresh Tokens Working
- ✅ RBAC Working
- ✅ Privacy Engine Working
- ✅ Audit Engine Working
- ✅ Login Screen Ready
- ✅ Dashboard Shell Ready
- ✅ Docker Environment Working
- ✅ CI/CD Pipeline Running

## Sprint 1 Deliverable Summary
- `SCR-001` Login ✅
- `SCR-020` Audit Foundation ✅
- `SCR-021` Tenant Settings Base ✅
- Authentication ✅
- Multi-Tenant Isolation ✅
- RBAC ✅
- Privacy Engine ✅
- Audit Framework ✅
- DevOps Foundation ✅

## Sprint 2 Dependency

Sprint 2 (Property Engine) शुरू करने की अनुमति तभी होगी जब Sprint 1 Exit Criteria के सभी बिंदु पूरे हो जाएँ।

- **Sprint 1 Status:** READY FOR EXECUTION ✅