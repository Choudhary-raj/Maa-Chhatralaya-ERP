# Maa Chhatralaya ERP - Deployment Guide

## Purpose

This document defines how Maa Chhatralaya ERP should be deployed, maintained and operated across environments.

Goals:

- Consistent Deployments
- Safe Releases
- Rollback Strategy
- Production Readiness
- SaaS Scalability

---

# Deployment Strategy

The project shall support:

✅ Development

✅ Staging

✅ Production

environments separately.

Never deploy directly from local development to production.

---

# Environment Architecture

Development
↓
Staging
↓
Production

---

# Environment Definitions

## Development Environment

Purpose:

Used by developers.

Characteristics:

- Local Machine
- Debug Mode
- Local PostgreSQL
- Local API

Example:

Host:

localhost

Database:

MaaChhatralayaDb

---

## Staging Environment

Purpose:

Pre-production testing.

Characteristics:

- Production-like setup
- Internal testing
- Sprint validation
- UAT Testing

Recommended:

Dedicated VM or Cloud Server

---

## Production Environment

Purpose:

Live Customer Usage

Characteristics:

- Secure
- Monitored
- Backed Up
- High Availability

---

# Recommended Infrastructure

## Application Layer

.NET 10 ASP.NET Core API

Recommended Hosting:

- Linux VPS
- Azure App Service
- AWS EC2
- Azure Container Apps
- Docker

Preferred:

Linux + Docker

---

## Database Layer

PostgreSQL

Recommended:

Dedicated Database Instance

Never host production database on a developer machine.

---

## Static Files

Future Plan:

- Azure Blob Storage
- AWS S3
- MinIO

Use for:

- Student Documents
- Complaint Attachments
- Hostel Documents

---

# Environment Variables

Never hardcode secrets.

Use:

appsettings.Development.json

appsettings.Staging.json

appsettings.Production.json

Sensitive values:

- Database Password
- JWT Secret
- SMTP Credentials
- API Keys

Must come from Environment Variables.

---

# Connection Strings

Development:

Stored locally.

Production:

Environment Variables only.

Never commit production secrets to GitHub.

---

# Build Process

Clean:

```powershell
dotnet clean
```

Restore:

```powershell
dotnet restore
```

Build:

```powershell
dotnet build
```

Publish:

```powershell
dotnet publish -c Release
```

---

# Database Migration Deployment

Before deployment:

Backup database.

Apply migrations:

```powershell
dotnet ef database update
```

Validate tables.

Verify migration history.

---

# Backup Strategy

## Database Backup

Frequency:

Daily

Retention:

30 Days

Minimum

---

## Application Backup

Frequency:

Every Release

Retain:

Latest 10 Releases

---

# Rollback Strategy

If deployment fails:

1. Stop application

2. Restore previous release

3. Restore database if needed

4. Verify system health

5. Resume service

Never deploy without rollback capability.

---

# Logging Strategy

Current:

✅ Serilog

Future:

- Centralized Logging
- Structured Logs
- Monitoring Dashboard

Log Categories:

- Authentication
- Authorization
- Database
- Business Operations
- Exceptions

---

# Monitoring Strategy

Future Tools:

- OpenTelemetry
- Application Insights
- Grafana
- Prometheus

Track:

- API Health
- Error Rates
- Response Times
- Database Connections

---

# Security Checklist

Before Production

## Authentication

✅ JWT

Future:

🔄 Refresh Tokens

---

## Authorization

✅ Role Based Access Control

---

## Multi-Tenant Security

Review:

- Tenant Isolation
- Data Access Rules
- Report Isolation

---

## Infrastructure Security

Required:

- HTTPS
- SSL Certificate
- Firewall
- Database Access Restrictions

---

# CI/CD Roadmap

Current Status:

❌ Not Implemented

Future Tool:

GitHub Actions

Pipeline:

Code Push
↓
Build
↓
Test
↓
Deploy to Staging
↓
Validate
↓
Deploy to Production

---

# Release Process

## Feature Development

Local Development

↓

Testing

↓

Commit

↓

Pull Request

↓

Merge

↓

Staging

↓

Production

---

# Git Release Checklist

Before every release:

✅ Build Success

✅ Database Updated

✅ Documentation Updated

✅ No Critical Errors

✅ Sprint Closed

✅ Commit Pushed

---

# Documentation Requirements

Before deployment:

Review:

- PROJECT_STATUS.md
- ARCHITECTURE.md
- SPRINT_HISTORY.md
- AI_CONTEXT.md
- DECISIONS_LOG.md
- TECHNICAL_DEBT.md

All documents must be current.

---

# SaaS Readiness Checklist

Phase 1

✅ Multi-Tenant

✅ Authentication

✅ RBAC

✅ Modules

✅ Reports

✅ Dashboard

---

Phase 2

🔄 Audit Trail Automation

🔄 Global Exception Strategy

🔄 Caching

🔄 Background Jobs

🔄 File Uploads

---

Phase 3

🔄 Subscription Plans

🔄 Billing

🔄 Licensing

🔄 Usage Tracking

---

# Current Deployment Status

Development:

✅ Ready

Staging:

❌ Not Yet Configured

Production:

❌ Not Yet Configured

CI/CD:

❌ Not Yet Configured

Automated Tests:

❌ Not Yet Implemented

---

Last Updated:

2026-12-08