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

Use appsettings files for non-sensitive defaults:

appsettings.Development.json

appsettings.Staging.json

appsettings.Production.json

JWT secret configuration:

- Development: store `Jwt:Key` in .NET User Secrets. From the `backend` directory, generate a unique 32-byte key and store it with:

```powershell
$bytes = New-Object byte[] 32
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$jwtKey = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Jwt:Key" $jwtKey --project .\MaaChhatralaya.API\MaaChhatralaya.API.csproj
$rng.Dispose()
Remove-Variable jwtKey
Remove-Variable bytes, rng
```

Do not commit the generated key.

- Staging and Production: provide `Jwt__Key` through the hosting platform's environment-variable or secret-management configuration.

Sensitive values:

- Database Password
- JWT Secret
- SMTP Credentials
- API Keys

Must come from Environment Variables.

The API validates that the JWT key is configured and at least 32 UTF-8 bytes during startup. The API will not start if this requirement is not met. Rotate the previously committed key; tokens signed with it will no longer validate after the new key is configured.

## Refresh Token Policy

- Access tokens expire after 15 minutes.
- Refresh tokens rotate on every refresh and expire after 7 days, subject to a 30-day absolute session-family lifetime.
- Only SHA-256 hashes of refresh tokens are stored. Reuse of a revoked token revokes its entire token family.
- Apply the generated `AddRefreshTokens` migration through the controlled database deployment process before deploying the refresh-token API. It has not been applied to any persistent database as part of implementation.

## Password Reset

- Set `PasswordReset:ResetLinkBaseUrl` to the front-end password-reset page URL. The tracked appsettings value is a local Development default; provide the production URL through environment-specific configuration or `PasswordReset__ResetLinkBaseUrl`.
- Reset tokens are random, URL-safe, stored only as SHA-256 hashes, expire after 30 minutes, and can be consumed only once.
- Reset links are logged only in Development. A production email-delivery provider is not configured; forgot-password requests still return the generic response, while an error is logged without including the reset token. Configure and test a provider before enabling password reset in production.
- Apply the generated `AddPasswordResetTokens` migration through the controlled database deployment process before deploying this flow. The migration is generated only and has not been applied to a persistent database.
- Passwords must be 8–128 characters and contain uppercase, lowercase, numeric, and special characters. New hashes use BCrypt enhanced SHA-384 handling so long passwords are not truncated by BCrypt's input limit; legacy BCrypt hashes remain supported.
- A successful password reset/change revokes refresh sessions and clears lockout state on reset. Existing stateless access JWTs remain valid until their 15-minute expiry.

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

# Automated Integration Tests

The integration test project uses Testcontainers to start a disposable PostgreSQL instance, apply EF Core migrations, seed test data, and reset the database between tests. Docker Engine must be running before executing the tests.

From the `backend` directory:

```powershell
dotnet restore .\MaaChhatralaya.slnx
dotnet test .\MaaChhatralaya.IntegrationTests\MaaChhatralaya.IntegrationTests.csproj -c Release
```

The tests must use only their disposable container database. Do not configure them to connect to Development, Staging, or Production databases.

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

✅ Rotating Refresh Tokens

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

🟡 Integration test suite added; Docker Engine is required to execute it.

---

Last Updated:

2026-12-08

---

# Reverse Proxy and HTTP Security

The API accepts `X-Forwarded-For` and `X-Forwarded-Proto` only from explicitly configured proxy addresses. Forwarded-header processing runs before rate limiting, so a trusted proxy's client IP is used as the rate-limit key. `ReverseProxy:KnownProxies` accepts individual IP addresses; `ReverseProxy:KnownNetworks` accepts CIDR ranges. Both default to empty, which disables forwarded-header processing. `ReverseProxy:ForwardLimit` defaults to one hop (allowed range: 1–10); increase it only when every intermediary hop is allowlisted.

Configure the immediate peer address(es) used by the ingress layer. For environment variables, use indexed keys such as:

```text
ReverseProxy__KnownProxies__0=<proxy-ip>
ReverseProxy__KnownNetworks__0=<proxy-cidr>
ReverseProxy__ForwardLimit=1
```

Configure only the settings appropriate to the deployment. Keep allowlists narrow and current; do not use `0.0.0.0/0`, `::/0`, or an equivalent unrestricted range. Invalid IP/CIDR or hop-limit configuration stops startup.

For Nginx, Traefik, IIS reverse proxy, or Azure App Service, ensure the ingress overwrites or sanitizes incoming forwarded headers and configure its actual source IP/CIDR in the API allowlist. Azure front-end address ranges may change; maintain them through the hosting platform's supported address/service-tag process. Do not enable a trust-all forwarded-header mode to avoid maintaining the allowlist.

The API redirects HTTP to HTTPS and enables one-year HSTS outside Development. HSTS is sent only for HTTPS responses. Security response headers include CSP, `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy`, and `Permissions-Policy`. CSP is configured with `SecurityHeaders:ContentSecurityPolicy`; the current value allows inline scripts/styles for Swagger UI. Reassess this allowance before serving browser content with a stricter policy.

## Production Requirements

### Forwarded Headers

Configure:

- ReverseProxy__KnownProxies
- ReverseProxy__KnownNetworks

### Authentication Rate Limits

The login, refresh, and password-reset endpoints use separate in-memory,
per-client-IP fixed windows. Defaults are 5, 10, and 5 requests per 60 seconds,
respectively. Configure each policy with `RateLimiting__Login__PermitLimit` and
`RateLimiting__Login__WindowSeconds`, or substitute `Refresh` or `PasswordReset`
for `Login`. Permit limits must be positive; window lengths must be 1 to
2147483 seconds. Invalid settings prevent startup.

Rejected requests return HTTP 429 with an `ErrorCode`, `TraceId`, and
`Retry-After` header. Clients sharing an IP also share a policy limit. Limits
are per API instance and reset when it restarts; they are not shared across
instances. Configure trusted proxies as described above so the client IP is
resolved correctly.

### Data Protection

Future MFA deployment requires
persistent shared Data Protection keys.

### Subscription Rollout

Existing tenants:

Status = UNASSIGNED

No quota enforcement until
SUPER_ADMIN assigns a plan.

### Security Headers

Enabled:

- CSP
- HSTS
- X-Content-Type-Options
- X-Frame-Options
- Referrer-Policy
- Permissions-Policy