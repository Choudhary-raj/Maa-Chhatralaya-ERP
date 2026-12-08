---
description: Maa Chhatralaya ERP project rules, architecture standards, security policies and development workflow.
applyTo: "**"
---
CRITICAL APPROVAL RULE

Before performing any sensitive, destructive, security-related,
deployment-related, database-related, or Git history modifying action,
always ask for explicit user confirmation.

Never perform the following automatically:

- File deletion
- Folder deletion
- Database deletion
- Data cleanup
- Data migration execution
- Schema changes
- Production configuration changes
- Secret rotation
- JWT key changes
- Git reset
- Git rebase
- Force push
- Branch deletion
- Mass refactoring
- Large-scale code removal
- Deployment actions

Always explain:
1. What will change
2. Which files will change
3. Expected impact
4. Risks involved

Wait for user approval before proceeding.

===================================================

PROJECT: Maa Chhatralaya ERP

PROJECT TYPE:
Multi-Tenant Hostel Management SaaS ERP

SOURCE OF TRUTH

Before making any changes, read:

1. AI_CONTEXT.md
2. PROJECT_STATUS.md
3. ARCHITECTURE.md
4. SPRINT_HISTORY.md
5. DECISIONS_LOG.md
6. TECHNICAL_DEBT.md
7. DEPLOYMENT_GUIDE.md

Priority Order:

1. AI_CONTEXT.md
2. PROJECT_STATUS.md
3. ARCHITECTURE.md
4. SPRINT_HISTORY.md
5. DECISIONS_LOG.md
6. TECHNICAL_DEBT.md
7. DEPLOYMENT_GUIDE.md

These files are the source of truth.

===================================================

ARCHITECTURE RULES

Follow Clean Architecture.

Layers:

- API
- Application
- Domain
- Persistence
- Infrastructure

Do not violate layer boundaries.

===================================================

DEVELOPMENT RULES

- Prefer modifying existing code before creating new code.
- Avoid duplicate files.
- Avoid duplicate DTOs.
- Avoid duplicate repositories.
- Avoid duplicate services.
- Follow current naming conventions.
- Keep build green.
- Preserve backward compatibility where possible.

===================================================

MULTI-TENANCY RULES

- Always respect TenantId.
- Never expose data across tenants.
- Preserve tenant isolation.

===================================================

SECURITY RULES

- Respect JWT Authentication.
- Respect RBAC.
- Respect Tenant Isolation.
- Never store production secrets in source control.
- Prefer Environment Variables for secrets.

===================================================

ERROR HANDLING RULES

Prefer:

- NotFoundException
- BusinessRuleException

Avoid generic exceptions when possible.

Preserve:

- ErrorCode support
- TraceId support
- Global Exception Middleware

===================================================

LOGGING RULES

Preserve:

- Structured Logging
- Request Logging Middleware
- TraceId Logging
- Duration Logging

===================================================

AUDIT RULES

Do not replace Audit Logs with application logs.

Preserve Audit Trail behavior.

===================================================

BUILD RULES

After changes:

1. Build project
2. Verify build success
3. Explain modified files
4. Explain impact

===================================================

DOCUMENTATION RULES

When architecture or major functionality changes, review:

- AI_CONTEXT.md
- PROJECT_STATUS.md
- ARCHITECTURE.md
- SPRINT_HISTORY.md
- DECISIONS_LOG.md
- TECHNICAL_DEBT.md
- DEPLOYMENT_GUIDE.md

Update only relevant sections.
Do not overwrite documentation.

===================================================

ROADMAP RULES

Do not assume current sprint.

Always determine project status from:

- AI_CONTEXT.md
- PROJECT_STATUS.md
- SPRINT_HISTORY.md

These files define current priorities.