# S0-10 Gap Analysis: prompt for Claude Code or Copilot

Paste everything below the line into the coding assistant, opened on the repository root.
If your document files are in other places, change the four paths in section 1 only.

---

## Role

You are a senior .NET solution architect doing a **read-only review**.

## Objective

Compare the current repository with four frozen specification documents and report, item by item, where the code already follows them and where it does not.

## 1. Documents to read first

Read these completely before looking at the code:

- `docs/master/PRD.md` (product rules, appendices K to O)
- `docs/master/DDS.md` (database design)
- `docs/master/AAS.md` (application architecture)
- `docs/master/API_Specification.md` (endpoint contract)

If a file is missing, say so at the top of your answer and continue with the others.

## 2. Hard rules

1. **Do not modify, create, rename or delete any file. Do not run migrations, builds that write to a database, or the application against real data.** Reading, searching and listing only. Print the report in your reply.
2. **Never guess.** If you cannot find evidence, write `No evidence found`. Do not invent file names, class names or line numbers. Open each file you cite and check the line numbers.
3. Quote paths exactly as they appear in the repository.
4. If the specification and the code disagree, the specification is the standard. Do not argue with the specification; report the difference.
5. Work in the passes of section 4 so the answer does not get cut off.

## 3. The checklist

For every row give: **Status**, **Evidence**, **Impact**, **Fix recommendation**.

- **Status:** `Compliant`, `Partial`, `Missing`, or `Conflicts` (the code does the opposite of the specification).
- **Evidence:** file path, class or method name, line numbers. For `Missing`, say where you looked.
- **Impact:** `High` (tenant isolation, security, data loss or money), `Medium` (wrong behaviour that is not dangerous), `Low` (naming or style).
- **Fix recommendation:** the smallest change that closes the gap, with a size: S (under a day), M (a few days), L (more).

| # | Check | Specification |
|---|---|---|
| 1 | Access token carries user, tenant, role, user type and session key | AAS 3.2 |
| 2 | Access token 15 minutes; refresh token 7 days (30 at most), rotated on every use | AAS 3.2 |
| 3 | Refresh token stored only as a hash in a `user_sessions` table; reuse of an old token revokes the whole family | DDS 7.1.12, AAS 3.3 |
| 4 | Session revocation is checked on every request | AAS 3.3 |
| 5 | Passwords hashed with Argon2id (PBKDF2 only for compatibility) | AAS 3.2 |
| 6 | Tenant is read only from the token; `SET LOCAL app.tenant_id` is run at the start of every transaction | AAS 3.5 |
| 7 | Row-level security enabled and forced on tenant tables; the application database role has no `DELETE` and no `BYPASSRLS` | DDS 1.6 |
| 8 | Standard columns on every table: identity `id`, `tenant_id`, audit columns, `row_version`, soft-delete columns | DDS 1.3 |
| 9 | Plural snake_case table names; status and type values as PostgreSQL enums with the values of Appendix K | DDS 1.1, PRD Appendix K |
| 10 | Composite tenant foreign keys between tenant tables | DDS 1.5 |
| 11 | Row-version trigger plus an EF Core concurrency token; a stale save answers HTTP 409 | DDS 1.8, AAS 4.5 |
| 12 | An audit row is written in the same transaction as the change; the audit table is append-only | AAS 5.1, DDS 5.1 |
| 13 | An outbox carries after-commit events | AAS 5.2 |
| 14 | Response envelope `{ success, message, data }`, error envelope and the `GEN-` error codes | API 3.3, 16.1 |
| 15 | Base path `/api/v1`; plural paths; state changes as `POST` verbs; no `DELETE` on business records | API 3.1, 3.2 |
| 16 | `Idempotency-Key` and `If-Match` are honoured | API 3.5, 3.6 |
| 17 | Correlation id and structured log fields (tenant, user); no passwords, tokens or personal data in logs | AAS 5.4 |
| 18 | A FluentValidation validator for every command | AAS 1.2 |
| 19 | Swagger/OpenAPI is generated and agrees with the specification | API 3.9 |
| 20 | Migrations are expand-then-contract and are run by a role separate from the application role | AAS 4.7, 6.4 |
| 21 | Project references point inward only: API to Application to Domain; Persistence and Infrastructure implement Application's interfaces | AAS 1.2 |
| 22 | Times stored in UTC (`timestamptz`); money stored as decimal, never floating point | DDS 1.10, AAS 4.8 |

## 4. Work in these passes

**Pass 1: map the repository.** Before anything else, list every `.sln`, `.slnx`, `Directory.Build.*`, Docker Compose file and CI/CD pipeline file you find, each with its path (they show how the solution, tests and pipeline are really set up). Then list the projects and what each references, the main packages and their versions, the folder structure, the database context and migrations, the authentication setup, and the existing endpoints. Show it as a short summary. Do not start the checklist yet.

**Pass 2: checklist rows 1 to 11.**

**Pass 3: checklist rows 12 to 22.**

**Pass 4: three extra comparisons.**

- **A. Database.** List every table the migrations create. Beside each, name the matching DDS table (or `No match`). Then list the DDS tables needed in Sprint 1 that do not exist: `tenants`, `branches`, `branch_settings`, `tenant_settings`, `users`, `system_roles`, `user_sessions`, `password_reset_tokens`, `audit_logs`, `number_sequences`, `outbox_messages`, `idempotency_keys`, `academic_sessions`, `subscription_plans`, `tenant_subscriptions`.
- **B. API.** List every existing endpoint with its path and verb. Beside each, name the matching endpoint of API Specification Section 2 or 9 (or `No match`), and note a different path style, verb or response shape.
- **C. Things the code has that the specification does not mention.** Each one is either something to keep and document, or something to remove.

**Pass 5: summary.**

- Counts of Compliant, Partial, Missing and Conflicts.
- The five highest-risk gaps, in order, with one sentence each on why.
- A proposed first backlog for Sprint 1: the fixes grouped as "must fix before any feature", "fix while building the feature", and "leave as is".
- Questions you could not answer from the code and need a person to answer.
- Anything you could not verify, and why.

## 5. Output format

One Markdown document with these headings, in order:

1. Documents read
2. Repository map (Pass 1)
3. Gap analysis table (rows 1 to 22 with the columns Status, Evidence, Impact, Fix recommendation)
4. Database comparison
5. API comparison
6. Extras in the code
7. Summary and proposed Sprint 1 backlog
8. Open questions and things not verified

Print it in your reply. I will save it as `docs/reference/gap-analysis-S0-10.md` myself.
