# Maa Chhatralaya ERP

## Technology Stack

- .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL
- JWT Authentication
- Role Based Authorization (RBAC)
- Clean Architecture

---

# Architecture

## API Layer

MaaChhatralaya.API

## Application Layer

MaaChhatralaya.Application

## Domain Layer

MaaChhatralaya.Domain

## Persistence Layer

MaaChhatralaya.Persistence

## Infrastructure Layer

MaaChhatralaya.Infrastructure

---

# Database Status

## Tables

✅ tenants
✅ system_roles
✅ users
✅ branches

✅ Hostels
✅ Rooms
✅ Beds
✅ Students

✅ BedAllocations

✅ FeeStructures
✅ FeeTransactions

✅ Complaints
✅ Attendances
✅ Visitors
✅ InventoryItems
✅ Notifications
✅ AuditLogs

✅ __EFMigrationsHistory

---

# Authentication

✅ JWT Authentication
✅ Refresh Token Rotation and Revocation
✅ Password Reset and Authenticated Password Change
✅ Password Strength Validation

## Roles

✅ SUPER_ADMIN
✅ ADMIN
✅ WARDEN
✅ ACCOUNTANT
✅ STUDENT

---

# Core Modules

## User Management

✅ Tenant
✅ Role
✅ User

## Hostel Management

✅ Hostel
✅ Room
✅ Bed

## Student Management

✅ Student CRUD

## Bed Allocation

✅ Allocate Bed
✅ Deallocate Bed

---

# Finance Module

## Fee Structure

✅ Create
✅ Get
✅ Update

## Fee Collection

✅ Create Transaction
✅ Finance Report

---

# Operations Modules

## Attendance

✅ Mark Attendance
✅ Student Attendance History
✅ Date Wise Attendance

## Visitor

✅ Check In
✅ Check Out
✅ Visitor History

## Complaint

✅ Raise Complaint
✅ Complaint History
✅ Resolve Complaint

## Inventory

✅ Create Item
✅ Get All Items
✅ Get By Id

## Notification

✅ Create Notification
✅ My Notifications
✅ Mark As Read

## Audit Log

✅ Recent Audit Logs

---

# Reports

## Student Report

✅ Student
✅ Branch
✅ Room
✅ Bed

Endpoint:

GET /api/Report/students

---

## Occupancy Report

✅ Total Beds
✅ Occupied Beds
✅ Vacant Beds
✅ Occupancy %

Endpoint:

GET /api/Report/occupancy

---

## Fee Collection Report

✅ Total Collection
✅ Transaction Count
✅ Average Transaction

Endpoint:

GET /api/Report/fees

---

## Complaint Summary Report

✅ Total Complaints
✅ Open Complaints
✅ Resolved Complaints

Endpoint:

GET /api/Report/complaints

---

# Dashboard

Status: IN PROGRESS

## Current KPIs

✅ Total Students
✅ Total Beds
✅ Occupied Beds
✅ Vacant Beds
✅ Open Complaints
✅ Visitors Inside Campus
✅ Total Collection

Endpoint:

GET /api/Dashboard/summary

---

# EF Core

## Applied Migrations

✅ InitialCreate
✅ AddRooms
✅ AddBeds
✅ AddStudents
✅ AddBedAllocation
✅ AddFeeTransactions
✅ AddFeeStructure
✅ AddHostelModule
✅ AddComplaintModule
✅ AddRemainingModules
✅ AddOperationalModules

---

# Current Sprint

v5.0 Dashboard Module

### Completed

✅ Security Hardening Phase

✅ SaaS Subscription Foundation

✅ Trial System

✅ Subscription Quota Enforcement

✅ Tenant Subscription Management

✅ Session Management

✅ 50 Integration Tests Passing
---

# Next Roadmap

## Dashboard Improvements

- Occupancy Percentage
- Transaction Count
- Total Complaints

## Advanced Reports

- Attendance Report
- Visitor Analytics
- Inventory Report
- Audit Report

## Frontend

- React Admin Panel
- Dashboard Widgets
- Charts & KPI Cards

---

# Project Status

Backend Completion: ~90%

Database Completion: 100%

Reporting Completion: 100%

Dashboard Completion: 70%

Frontend Completion: 0%

## Latest Completed Milestones

### Security Status

Completed:
- JWT Authentication
- RBAC
- Multi-Tenant Isolation
- Audit Trail
- Global Exception Framework
- Structured Request Logging
- Configurable IP-based rate limiting for login, refresh, and password reset (commit 57202e2)
- Structured HTTP 429 responses with Retry-After

Pending:
- JWT Secret Migration
- Rate-limiting deployment review for shared IPs and multiple instances
- Account Lockout
- Security Headers

### v7.7 - Global Exception Framework

Completed:
- Custom NotFoundException
- Custom BusinessRuleException
- Enhanced Global Exception Middleware
- ErrorCode support in API responses
- TraceId support for troubleshooting
- Structured error response format

Impact:
- Consistent API error handling
- Better debugging and production diagnostics
- Foundation for standardized error management

### v7.8 - Structured Logging Foundation

Completed:
- RequestLoggingMiddleware
- Request logging extension
- Request execution time tracking
- HTTP status code logging
- TraceId logging
- Serilog integration enhancement

Impact:
- Improved observability
- Faster troubleshooting
- Production monitoring foundation

---

# Security Settings Module

Status: ✅ Implemented and integration-tested

Completed:
- Security profile and active-session endpoints
- Password change with current-password verification and session invalidation
- Session-specific and all-other-session revocation
- Session-bound JWT validation and audit events
- `AddUserSessions` migration generated; pending controlled deployment

The migration has not been applied to a persistent database.

## Reverse Proxy and Security Headers

Status: ✅ Implemented

- Added allowlist-based forwarded-header handling for configured proxy IPs and CIDRs; empty allowlists do not trust forwarded headers.
- Forwarded client IP processing occurs before rate limiting.
- Added warning logs for malformed forwarded headers and forwarded headers from untrusted peers.
- Enabled HTTPS redirection, one-year HSTS outside Development, and configurable CSP plus standard security headers.
- Added integration coverage for all configured security headers.

Deployment must populate the proxy allowlist with the actual ingress peer addresses before relying on forwarded client IPs or forwarded HTTPS scheme.

## Subscription Foundation

Status: ✅ Implemented; migration generated, not applied

- Existing tenants are backfilled to `Unassigned` with no plan and continue normal operation without quota enforcement or feature restrictions.
- New tenants receive a 30-day Starter Trial; trial resource creation is unrestricted.
- SUPER_ADMIN can review tenant usage, assign plans, manage trial duration, and change subscription status. Quotas are enforced only after explicit SUPER_ADMIN activation/assignment.
- Subscription usage is calculated from live, tenant-scoped counts.
- `AddSubscriptionFoundation` has not been applied to a persistent database. Billing/payment processing is not included.

## Tenant Isolation Hardening - Phase 1

Status: Implemented and validated; not yet deployed.

- Hostel list, lookup, update, and deactivation are scoped to the current tenant; foreign hostels return not found. SUPER_ADMIN hostel creation for a specified tenant remains available.
- Student creation checks that the specified branch, room, and bed belong to the current tenant. Room creation checks branch ownership. Foreign and nonexistent references receive the same not-found response.
- Release build succeeded with no warnings. The 10 focused tenant-isolation cases and all 69 integration cases passed using a disposable PostgreSQL container.
- Remaining work includes bed-to-room ownership validation, student and hostel role-policy review, relationship consistency checks, review of existing data, and broader tenant-isolation review.

## Student Authorization

Student endpoint role restrictions are implemented: SUPER_ADMIN, ADMIN, and WARDEN can create and update; SUPER_ADMIN, ADMIN, ACCOUNTANT, and WARDEN can read; and only SUPER_ADMIN and ADMIN can deactivate. Student self-service and ownership mapping are not implemented. Existing tenant isolation remains in effect.

## Next Priority

Super Admin SaaS Portal

Planned Features:

- Tenant Registry
- Subscription Administration
- Trial Management
- Usage Analytics
- Suspend / Activate Tenant