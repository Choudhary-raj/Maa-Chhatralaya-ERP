# Maa Chhatralaya ERP - Technical Debt Register

## Purpose

This document tracks:

- Known technical debt
- Pending improvements
- Architectural gaps
- Future refactoring work
- Security improvements
- Performance optimizations

Important:

Technical debt is not necessarily a bug.

Technical debt is work intentionally postponed to maintain sprint progress.

---

# Priority Levels

🔴 Critical

Must be completed before production.

🟠 High

Should be completed before major expansion.

🟡 Medium

Important but not blocking.

🟢 Low

Can be completed later.

---

# Dashboard Module

Status:

🔄 In Progress

Priority:

🟡 Medium

Pending:

- Occupancy Percentage KPI
- Transaction Count KPI
- Total Complaints KPI
- Dashboard Validation

Impact:

Dashboard not fully representative.

---

# Security

Status:

🔄 Pending

Priority:

🔴 Critical

Pending:

- Refresh Token Strategy
- Password Reset Flow
- Email Verification
- Account Lockout
- Brute Force Protection

Impact:

Production security not yet complete.

---

# Audit Trail Automation

Status:

🔄 Pending

Priority:

🟠 High

Current State:

Audit module exists.

Missing:

- Automatic audit generation
- Middleware integration
- User action tracking

Impact:

Administrative traceability incomplete.

---

# Exception Handling

Status:

🔄 Partial

Priority:

🟠 High

Current State:

Global Exception Middleware exists.

Review Required:

- Validation exception handling
- Authorization exception handling
- Database exception handling

Impact:

Error consistency may vary.

---

# Caching

Status:

❌ Not Started

Priority:

🟡 Medium

Future Options:

- IMemoryCache
- Redis

Targets:

- Dashboard
- Reports
- Static Configuration

Impact:

Potential performance bottlenecks.

---

# Background Jobs

Status:

❌ Not Started

Priority:

🟡 Medium

Future Options:

- Hangfire
- Quartz.NET

Candidates:

- Notifications
- Report Generation
- Scheduled Tasks

Impact:

Long-running jobs currently synchronous.

---

# File Management

Status:

❌ Not Started

Priority:

🟡 Medium

Future Features:

- File Upload
- Student Documents
- Hostel Documents
- Complaint Attachments

Impact:

Document management unavailable.

---

# Automated Testing

Status:

❌ Not Started

Priority:

🔴 Critical

Required:

- Unit Tests
- Integration Tests
- Repository Tests
- API Tests

Target:

80%+ coverage for core modules.

Impact:

Regression risk increases.

---

# CI/CD Pipeline

Status:

❌ Not Started

Priority:

🟠 High

Suggested:

- GitHub Actions
- Build Validation
- Automated Testing
- Deployment Pipelines

Impact:

Manual deployment risk.

---

# SaaS Readiness

Status:

🔄 Partial

Priority:

🟠 High

Completed:

✅ Multi-Tenancy

✅ RBAC

✅ Tenant-Aware Modules

Pending:

- Subscription Plans
- Billing
- Licensing
- Usage Metering

Impact:

Commercial SaaS model incomplete.

---

# Tenant Isolation Review

Status:

🔄 Review Required

Priority:

🔴 Critical

Review:

- TenantId filtering
- Cross Tenant Access
- Report Isolation
- Dashboard Isolation

Impact:

Most important production security concern.

---

# API Standardization

Status:

🔄 Review Required

Priority:

🟡 Medium

Review:

- Naming conventions
- Consistent responses
- DTO consistency

Impact:

Maintainability improvement.

---

# Performance Optimization

Status:

Future

Priority:

🟢 Low

Targets:

- Dashboard queries
- Reporting queries
- EF Core optimization
- Database indexing

Impact:

Needed after growth.

---

# Monitoring & Observability

Status:

❌ Not Started

Priority:

🟠 High

Future Features:

- Health Checks
- Application Metrics
- Error Tracking
- Monitoring Dashboard

Tools:

- Serilog
- OpenTelemetry
- Application Insights

Impact:

Production visibility limited.

---

# Frontend Platform

Status:

Future

Priority:

🟡 Medium

Pending:

- React Frontend
- Admin Portal
- Warden Portal
- Student Portal

---

# Mobile Platform

Status:

Future

Priority:

🟢 Low

Planned:

- Android App
- Push Notifications
- Mobile Dashboard

---

# Technical Debt Rules

When closing a sprint:

Review:

1. New debt introduced

2. Existing debt removed

3. Priority changes

Update this file accordingly.

Never hide technical debt.

Document it.

Track it.

Prioritize it.

---

# Current Top 5 Priorities

1. Dashboard Completion

2. Audit Trail Automation

3. Automated Testing

4. Tenant Isolation Review

5. Global Exception Strategy Hardening

---

Last Updated:

2026-12-08