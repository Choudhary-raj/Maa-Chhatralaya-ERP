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