# Maa Chhatralaya ERP - Architecture

## Overview

Maa Chhatralaya ERP is a multi-tenant Hostel Management System built using:

- ASP.NET Core Web API (.NET 10)
- Entity Framework Core
- PostgreSQL
- JWT Authentication
- Role Based Access Control (RBAC)
- Clean Architecture

---

# Solution Structure

backend/

├── MaaChhatralaya.API
├── MaaChhatralaya.Application
├── MaaChhatralaya.Domain
├── MaaChhatralaya.Persistence
├── MaaChhatralaya.Infrastructure
├── PROJECT_STATUS.md
└── ARCHITECTURE.md

---

# Clean Architecture

## API Layer

Responsibilities:

- Controllers
- Authentication
- Authorization
- API Responses
- Middleware

Examples:

- AuthController
- StudentController
- AttendanceController
- DashboardController

---

## Application Layer

Responsibilities:

- Services
- DTOs
- Validators
- Business Rules

Examples:

- StudentService
- AttendanceService
- DashboardService
- ReportService

---

## Domain Layer

Responsibilities:

- Entities
- Repository Interfaces
- Core Domain Logic

Examples:

- Student
- Room
- Complaint
- Notification

---

## Persistence Layer

Responsibilities:

- DbContext
- Repository Implementations
- EF Core Configurations
- Migrations

Examples:

- HostelDbContext
- StudentRepository
- DashboardRepository

---

## Infrastructure Layer

Responsibilities:

- JWT Services
- Current User Context
- External Integrations

Examples:

- JwtTokenService
- CurrentUserService

---

# Database Architecture

## Core Tables

- tenants
- system_roles
- users
- branches

---

## Hostel Management

- Hostels
- Rooms
- Beds

Relationships:

Hostel
↓
Room
↓
Bed

---

## Student Management

- Students
- BedAllocations

Relationships:

Student
↓
BedAllocation
↓
Bed

---

## Finance

- FeeStructures
- FeeTransactions

Relationships:

Student
↓
FeeTransaction

---

## Operations

### Attendance

Table:

- Attendances

### Visitor

Table:

- Visitors

### Complaint

Table:

- Complaints

### Inventory

Table:

- InventoryItems

### Notifications

Table:

- Notifications

### Audit

Table:

- AuditLogs

---

# Security Architecture

## Authentication

JWT Token

Flow:

Login
↓
Generate JWT
↓
Authorize Requests

---

## Authorization

Roles:

- SUPER_ADMIN
- ADMIN
- WARDEN
- ACCOUNTANT
- STUDENT

Policy:

[Authorize]

or

[Authorize(Roles="SUPER_ADMIN")]

---

# Repository Pattern

Controller
↓
Service
↓
Repository Interface
↓
Repository
↓
DbContext
↓
PostgreSQL

---

# Reporting Architecture

## Student Report

Source:

- Students
- Branches
- Rooms
- Beds

Endpoint:

GET /api/Report/students

---

## Occupancy Report

Source:

- Beds

Endpoint:

GET /api/Report/occupancy

Metrics:

- Total Beds
- Occupied Beds
- Vacant Beds
- Occupancy %

---

## Fee Collection Report

Source:

- FeeTransactions

Endpoint:

GET /api/Report/fees

Metrics:

- Total Collection
- Transaction Count
- Average Collection

---

## Complaint Summary Report

Source:

- Complaints

Endpoint:

GET /api/Report/complaints

Metrics:

- Total Complaints
- Open Complaints
- Resolved Complaints

---

# Dashboard Architecture

DashboardController
↓
DashboardService
↓
IDashboardRepository
↓
DashboardRepository
↓
HostelDbContext

Current KPIs:

- Total Students
- Total Beds
- Occupied Beds
- Vacant Beds
- Open Complaints
- Visitors Inside Campus
- Total Collection

Endpoint:

GET /api/Dashboard/summary

---

# EF Core Migration Strategy

Workflow:

1. Create Entity
2. Add DbSet
3. Add Repository
4. Create Migration
5. Update Database

Commands:

dotnet ef migrations add MigrationName

dotnet ef database update

---

# Applied Migrations

- InitialCreate
- AddRooms
- AddBeds
- AddStudents
- AddBedAllocation
- AddFeeTransactions
- AddFeeStructure
- AddHostelModule
- AddComplaintModule
- AddRemainingModules
- AddOperationalModules

---

# Current Business Modules

✅ Authentication

✅ Role Management

✅ User Management

✅ Branch Management

✅ Hostel Management

✅ Room Management

✅ Bed Management

✅ Student Management

✅ Bed Allocation

✅ Fee Structure

✅ Fee Transactions

✅ Attendance

✅ Visitor

✅ Complaint

✅ Inventory

✅ Notification

✅ Audit Log

✅ Reports

✅ Dashboard

---

# Product Maturity Roadmap

This roadmap defines the strategic evolution of Maa Chhatralaya ERP from a hostel ERP into a secure enterprise-grade SaaS platform.

---

## Phase 1 - Core SaaS Foundation

Status:

✅ Almost Complete

Completed:

- Multi Tenancy
- Authentication
- RBAC
- Operational Modules
- Reporting Layer
- Dashboard Foundation

---

## Phase 2 - Enterprise Features

Status:

🔄 Planned

Features:

- Audit Trail Automation
- Global Exception Strategy
- Caching
- Background Jobs
- File Uploads

Objective:

Enterprise-grade backend foundation.

---

## Phase 3 - SaaS Platform

Status:

⏳ Future

Features:

- SaaS Subscription Model
- Tenant Isolation Hardening
- Billing
- Licensing
- Usage Tracking

Objective:

Commercial SaaS readiness.

---

## Phase 4 - DevOps & Quality

Status:

⏳ Future

Features:

- Development Environment
- Staging Environment
- Production Environment
- CI/CD
- Automated Testing

Objective:

Production-grade delivery pipeline.

---

## Phase 5 - Frontend Platform

Status:

⏳ Future

Features:

- React Frontend
- Admin Portal
- Warden Portal
- Student Portal

Objective:

Modern web experience.

---

## Phase 6 - Platform Expansion

Status:

⏳ Future

Features:

- Mobile App
- Analytics
- Monitoring
- Observability
- Advanced Notifications

Objective:

Enterprise software maturity.

# Future Roadmap

## Phase 2

- Dashboard Widgets
- Analytics
- Graphs
- Monthly Reports

## Phase 3

- React Frontend
- Admin Portal
- Student Portal

## Phase 4

- SMS Integration
- Email Integration
- Push Notifications

## Phase 5

- Mobile App