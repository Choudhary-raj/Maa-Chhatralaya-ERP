# AI Tool Readiness Checklist

Owner: Maa Chhatralaya ERP
Classification: Internal
Version: 1.0
Status: Approved
Last Updated: 2026-12-12

## Purpose

No AI platform may receive repository access until the repository owner has completed a documented security review and approved the resulting risk state.

This checklist protects source code, credentials, customer data, infrastructure configuration, build pipelines, branches, and deployment environments from accidental disclosure or unauthorized use.

It applies to AI platforms, coding agents, autonomous development tools, repository assistants, and AI orchestration systems, including:

- Antigravity
- GitHub Copilot Workspace
- Cursor
- Claude Code
- Windsurf
- OpenHands
- Devin
- Future AI coding agents and repository assistants

## Scope

This review covers:

- The repository and all tracked files
- Git branches and remote repository configuration
- Master and project documentation
- Source code and configuration files
- Environment and deployment configuration
- Build, test, and release pipelines
- CI/CD artifacts and workflow logs
- Development, staging, and production environments
- Credentials, keys, certificates, exports, backups, customer data, and sensitive files
- Repository permissions and environment access that will be granted to the AI tool

Out-of-scope systems may be reviewed separately if the AI tool is intended to access them.

## Approval Criteria

### GREEN - Approved

- No unresolved secret, credential, certificate, customer-data, or high-severity security finding
- Required scans completed successfully or with explicitly reviewed exceptions
- Repository and environment permissions are least-privilege
- Approval evidence is retained
- Access is limited to the approved repositories, branches, and environments

### YELLOW - Conditional

- No unresolved critical or production-secret exposure
- One or more medium or lower findings remain open with an owner, expiry date, and mitigation
- Access is limited to a safe scope until findings are closed
- Approval requires explicit owner authorization and may impose time or scope limits

### RED - Denied

- Exposed credentials, production secrets, connection strings, private keys, certificates, customer data, backups, or sensitive exports
- Unreviewed high-severity secret, code, or dependency findings
- Unknown repository or environment contents
- Missing scan evidence for the required approval state
- Required least-privilege controls cannot be enforced

Repository access is denied by default if evidence is missing or the approval state cannot be determined.

---

# Phase 1 - Repository Security Review

Review every tracked and untracked file relevant to the repository's effective access surface.

## Secret and Sensitive Data Checklist

| Check | PASS / FAIL | Evidence |
|---|---|---|
| Secrets are not stored in tracked files | [ ] PASS / [ ] FAIL |  |
| API keys are not stored in source or configuration | [ ] PASS / [ ] FAIL |  |
| Access tokens are not stored in source or configuration | [ ] PASS / [ ] FAIL |  |
| JWT secrets and signing keys are not exposed | [ ] PASS / [ ] FAIL |  |
| Production database credentials are not exposed | [ ] PASS / [ ] FAIL |  |
| Production connection strings are not exposed | [ ] PASS / [ ] FAIL |  |
| Private certificates or certificate keys are not present | [ ] PASS / [ ] FAIL |  |
| Encryption keys are not present or disclosed | [ ] PASS / [ ] FAIL |  |
| Customer or student data is not included in the repository | [ ] PASS / [ ] FAIL |  |
| Database backups are not present or accessible | [ ] PASS / [ ] FAIL |  |
| Data exports or reports are not present unless authorized and sanitized | [ ] PASS / [ ] FAIL |  |
| `.env`, key, credential, and certificate files are excluded appropriately | [ ] PASS / [ ] FAIL |  |
| Git history is free of unresolved exposed secrets | [ ] PASS / [ ] FAIL |  |

Any FAIL is a RED finding unless a verified cleanup and revalidation has already occurred.

---

# Phase 2 - Secret Scanning

Run secret scanning and capture the command output or CI evidence.

```powershell
# Repository and remote review
git status
git branch
git remote -v

# Tracked file inventory
git ls-files

# Gitleaks repository scan
gitleaks detect --source .

# Gitleaks scan across Git history
gitleaks detect --source . --log-opts="--all"

# Review ignore rules
Get-Content .gitignore
Get-Content .gitleaksignore
```

The Gitleaks configuration and any allowlisted findings must be reviewed. Confirm that every exception has a valid fingerprint, rationale, owner, and expiration or closure plan.

## Secret Search Examples

```powershell
# Secret and credential terms
Get-ChildItem -Recurse -File -Force |
  Select-String -Pattern '(?i)(api[_-]?key|access[_-]?token|jwt[_-]?secret|password|secret|connection[_-]?string|private[_-]?key)'

# Certificate and key files
Get-ChildItem -Recurse -File -Force |
  Where-Object {
    $_.Extension -match '\.(pem|pfx|p12|key|crt|cer|der)$'
  } |
  Select-Object FullName, Length, LastWriteTime

# Backup and export files
Get-ChildItem -Recurse -File -Force |
  Where-Object {
    $_.Extension -match '\.(bak|backup|sql|dump|gz|zip|7z|rar|csv|xlsx|xls|json)$'
  } |
  Select-Object FullName, Length, LastWriteTime
```

| Check | PASS / FAIL | Evidence |
|---|---|---|
| Gitleaks detects no unresolved secret | [ ] PASS / [ ] FAIL |  |
| Repository status and remote configuration were reviewed | [ ] PASS / [ ] FAIL |  |
| Secret searches returned no unapproved credentials | [ ] PASS / [ ] FAIL |  |
| Private certificates and key files were reviewed | [ ] PASS / [ ] FAIL |  |
| Backup and export files were reviewed | [ ] PASS / [ ] FAIL |  |
| `.gitignore` and `.gitleaksignore` exceptions were reviewed | [ ] PASS / [ ] FAIL |  |

---

# Phase 3 - Security and Dependency Scanning

Review all available repository security evidence:

- Secret scanning
- Code scanning
- Dependency vulnerability scanning
- Pull-request validation
- Build validation
- Migration safety
- Integration test evidence
- Branch protection and required-check status

For the .NET solution:

```powershell
dotnet restore .\backend\MaaChhatralaya.slnx
dotnet build .\backend\MaaChhatralaya.slnx -c Release
dotnet list .\backend\MaaChhatralaya.slnx package --vulnerable --include-transitive
dotnet list .\backend\MaaChhatralaya.slnx package --outdated
```

Dependency currency and dependency vulnerability are separate review concerns.

| Check | PASS / FAIL | Evidence |
|---|---|---|
| Code scanning has no unresolved critical or high finding | [ ] PASS / [ ] FAIL |  |
| Dependency scanning has no unresolved critical or high finding | [ ] PASS / [ ] FAIL |  |
| Outdated package review completed | [ ] PASS / [ ] FAIL |  |
| Build validation is passing | [ ] PASS / [ ] FAIL |  |
| Required CI checks are passing | [ ] PASS / [ ] FAIL |  |
| Migration safety evidence is reviewed | [ ] PASS / [ ] FAIL |  |
| Integration and authentication test evidence is reviewed | [ ] PASS / [ ] FAIL |  |

## Branch Protection Review

Review:

- Branch protection configuration
- Required status checks
- Direct push restrictions
- Pull-request requirements
- Merge policy enforcement

| Check | PASS / FAIL | Evidence |
|---|---|---|
| Branch protection configuration reviewed | [ ] PASS / [ ] FAIL |  |
| Required status checks reviewed | [ ] PASS / [ ] FAIL |  |
| Direct push restrictions reviewed | [ ] PASS / [ ] FAIL |  |
| Pull-request controls reviewed | [ ] PASS / [ ] FAIL |  |

---

# Phase 4 - AI Platform Due Diligence

## Purpose

Evaluate the AI platform itself before granting repository access.

| Question | Response |
|---|---|
| Can access be revoked? |  |
| Is data retention documented? |  |
| Are privacy controls documented? |  |
| Are permissions configurable? |  |
| Can repository scope be limited? |  |
| Are audit logs available? |  |
| Is vendor documentation reviewed? |  |
| Is enterprise privacy available? |  |
| Does the platform require source-code retention? |  |
| Does the platform support least-privilege access? |  |
| Does the platform use repository data for model training? |  |

| Check | PASS / FAIL | Evidence |
|---|---|---|
| Vendor documentation reviewed | [ ] PASS / [ ] FAIL |  |
| Privacy model reviewed | [ ] PASS / [ ] FAIL |  |
| Permission model reviewed | [ ] PASS / [ ] FAIL |  |
| Data retention reviewed | [ ] PASS / [ ] FAIL |  |
| Access revocation capability confirmed | [ ] PASS / [ ] FAIL |  |

---

# Phase 5 - Repository Access and Least Privilege

Document exactly what access is being requested before approval.

| Permission | Requested | Approved | Limit |
|---|---|---|---|
| Repository read | [ ] | [ ] |  |
| Repository write | [ ] | [ ] |  |
| Branch creation | [ ] | [ ] |  |
| Branch protection bypass | [ ] | [ ] |  |
| Pull-request creation | [ ] | [ ] |  |
| Pipeline read | [ ] | [ ] |  |
| Pipeline execution | [ ] | [ ] |  |
| Secrets and environment variables | [ ] | [ ] |  |
| Staging environment | [ ] | [ ] |  |
| Production environment | [ ] | [ ] |  |
| Customer or tenant data | [ ] | [ ] |  |
| Organization administration | [ ] | [ ] |  |
| Security settings modification | [ ] | [ ] |  |

## Permission Rules

- Grant read access before write access unless a write requirement is approved.
- Limit access to named repositories, branches, projects, and environments.
- Do not grant production access for development, review, or diagnostic tasks.
- Do not grant secret-store, certificate, backup, or deployment permissions unless explicitly required.
- Require separate approval for commits, pushes, force operations, releases, migrations, and production changes.
- Revoke access when the AI platform or project no longer requires it.

| Check | PASS / FAIL | Evidence |
|---|---|---|
| Requested permissions match the documented task | [ ] PASS / [ ] FAIL |  |
| No production access is granted unnecessarily | [ ] PASS / [ ] FAIL |  |
| Secret-store and deployment permissions are excluded unless approved | [ ] PASS / [ ] FAIL |  |
| Branch protections remain enforced | [ ] PASS / [ ] FAIL |  |
| Audit logging and access review are available | [ ] PASS / [ ] FAIL |  |

---

# Phase 6 - Final Approval

Record the platform, owner, repository, branches, environments, approval state, review date, and expiration or reassessment date.

| Field | Value |
|---|---|
| AI platform |  |
| Repository |  |
| Approved branches |  |
| Approved environments |  |
| Requested permissions |  |
| Reviewer |  |
| Review date |  |
| Approval state | GREEN / YELLOW / RED |
| Reassessment date |  |
| Conditions or exceptions |  |

Approval is valid only for the scope and period documented above.

Reassess before continued access after:

- Major architecture changes
- Authentication or authorization changes
- Tenancy or tenant-isolation changes
- Infrastructure or deployment changes
- Credential, certificate, or key rotation
- Dependency or framework upgrades
- New secret findings
- Repository history changes
- Addition of customer data, backups, exports, or sensitive configuration

# Final Verification Before Access

Before approving repository access:

- [ ] Repository status reviewed
- [ ] Branch and remote configuration reviewed
- [ ] Gitleaks evidence reviewed
- [ ] Secret and sensitive-file searches reviewed
- [ ] Code and dependency scanning reviewed
- [ ] Least-privilege permissions documented
- [ ] Critical findings resolved or explicitly rejected under authority
- [ ] GREEN, YELLOW, or RED state recorded
- [ ] Approval evidence retained

If validation evidence is missing or a critical finding remains unresolved, the default decision is DENY until verification is completed.
