# S0-04 Database Baseline Migration Design Specification

**Status:** Approved design; generated artifacts remain subject to artifact review
**Scope:** S0-04 database baseline primitives only
**Execution status:** No migration or database update was executed during artifact generation.

This design follows the [S0-04 pre-implementation decisions](./S0-04_PRE_IMPLEMENTATION_DECISIONS.md), [Implementation Plan §11.2](../MASTER/IMPLEMENTATION_PLAN_v1.0.md), [DDS §1 and §7.2](../MASTER/DDS_v1.0.md), and [AAS §§3.5, 4.4, and 4.7](../MASTER/AAS_v1.0.md).

**Approval note:** The project owner confirmed governance approval and authorized artifact generation. This design uses the approved exact choices—35 enums, `public` schema, `maa_chhatralaya_app`, `maa_chhatralaya_migrator`, and a separate provisioning administrator. Generated artifacts still require review; no execution is authorized here.

## 1. Design Boundaries

- One additive EF Core migration is planned.
- PostgreSQL role bootstrap is a separate, controlled provisioning operation, not an EF migration.
- The database migration installs reusable primitives. It does not create, rename, convert, or alter legacy business tables.
- The tenant context contract is implemented in Persistence transaction handling. `app.tenant_id` is transaction-local runtime state, not a persistent database row or a migration-time tenant value.
- The policy template is a separate versioned design/test artifact. It is exercised against disposable test relations and is not installed on legacy business tables by this baseline migration.
- The baseline does not attach row-version or append-only triggers to the existing model's tables.
- No baseline migration step seeds tenants, business data, or credentials.

## 2. Migration Object List

### EF migration: one additive migration

| Object | Planned contents | Boundary and adoption rule |
|---|---|---|
| Extension | `btree_gist` in the approved schema. | If installation requires elevated provider privileges, provisioning installs it first; migration verifies it. No automatic extension removal. |
| PostgreSQL enum types | Exactly the 35 names and ordered labels in the approved enum manifest, in `public`. | Verify any existing matching type's schema, labels, order, owner, and dependencies. A mismatch or unexpected-schema type aborts rather than being silently skipped or replaced. No legacy column conversion. |
| Row-version trigger function | Reusable function that increments an existing `row_version` from its stored value once per row update. | Function only; no trigger attachment to legacy tables. Test attachment is limited to disposable relations. |
| Append-only rejection trigger function | Reusable function that rejects `UPDATE` and `DELETE` on a relation explicitly designated append-only. | Function only; no attachment to the current audit table. Runtime grants separately prohibit update/delete/truncate. |
| EF migration history entry | EF records the one migration after its operations complete. | Must be associated with the explicitly approved target and `maa_chhatralaya_migrator` identity. No application-startup migration. |

### Separate provisioning and verification artifacts (not EF migration objects)

| Artifact or behavior | Design |
|---|---|
| PostgreSQL roles and grants | Provisioning operation establishes the named runtime and migration login roles, ownership boundaries, and effective privileges. The administrator credential is separate and never embedded in the EF migration. |
| Tenant context contract | Persistence sets validated positive tenant ID with transaction-local semantics before tenant-scoped statements. No context is configured by the migration. |
| RLS policy template | Versioned template uses `app.tenant_id`, enabled and forced RLS, and tenant predicates for both visibility and writes. It contains no session-settable platform bypass. Exercise only on disposable relations in this story. |
| Disposable test relations and triggers | Test setup creates isolated relations, attaches the template and trigger functions, verifies behavior, then discards the database/container. They are not product tables or persistent migration objects. |

## 3. Migration Steps and Dependency Order

### Phase A — Preflight and role provisioning

1. **Approve the prerequisite decisions.** Confirm the enum manifest, role names, schema, target-selection and credential strategy in the pre-implementation decisions document.
2. **Select the target explicitly.** Record the disposable database identity for rehearsal. Persistent targets are out of scope until separately approved.
3. **Inspect current state read-only.** For an upgrade rehearsal, verify the existing EF migration head, object ownership, extension state, type definitions, and privileges before running an upgrade.
4. **Provision roles separately.** An authorized administrator establishes `maa_chhatralaya_app` and `maa_chhatralaya_migrator`. Check effective grants, inherited memberships, `PUBLIC`, ownership, and future-object defaults. Do not grant the runtime role schema administration or elevated extension privileges.
5. **Resolve extension capability.** Determine whether the controlled migration identity may install `btree_gist`. If not, provision the extension administratively in the disposable target before migration; the migration must verify the required state. Do not elevate the runtime role.

### Phase B — Single additive EF migration

6. **Create or verify the extension.** Verify `btree_gist` schema and installed state. Unexpected placement or incompatible state stops the rehearsal.
7. **Create or verify the enum manifest.** Process each type in an explicit deterministic order. Matching types are accepted only after exact schema, ordered-label, owner, and dependency checks. Incompatible state aborts; no type is dropped, altered, renamed, or shadowed.
8. **Create reusable trigger functions.** Add the row-version and append-only functions without attaching them to existing relations.
9. **Complete EF migration history.** EF history must advance only if all migration operations succeeded. On failure, verify transaction and catalog state; do not assume partially created extension/type state was rolled back identically on every managed PostgreSQL provider.

### Phase C — Disposable contract verification

10. **Run context and RLS tests.** Using disposable relations only, set and clear tenant context through the same Persistence transaction contract intended for application use. Attach the RLS template and verify `ENABLE` and `FORCE`.
11. **Run trigger and privilege tests.** Attach the version and append-only functions to test relations. Test effective roles and trigger behavior independently; a denied statement due only to missing privileges does not prove trigger enforcement.
12. **Discard only the disposable target.** Do not reuse disposable setup or cleanup credentials in the runtime assertion connection.

## 4. Upgrade Path

The upgrade rehearsal starts from a disposable database initialized by the **current EF migration chain** and proceeds through the single additive baseline migration.

1. Capture the starting EF migration head and catalog inventory.
2. Provision roles independently of EF and connect using the explicitly designated migration identity.
3. If an extension or enum type already exists, validate it exactly before adoption. An incompatible definition or unexpected schema is a hard stop; resolve through reviewed remediation, not an automatic migration repair.
4. Apply the baseline migration and verify exactly the approved additive objects were introduced.
5. Compare pre/post inventories to confirm no legacy table, column, constraint, data, or existing migration history was altered except for the new EF migration-history entry.
6. Connect separately as the runtime role and run the disposable context, RLS, row-version, append-only, and privilege checks.
7. Repeat against a fresh disposable database to ensure fresh-install and upgrade paths converge on the same baseline objects.

The upgrade path does not switch a persistent API to the new credentials, enable RLS on existing business tables, or imply any persistent database was migrated.

## 5. Rollback Path

### Failure during disposable verification

- Stop the rehearsal and record the failing step, connected role, and observed catalog state.
- Discard and recreate the disposable database/container using its isolated test lifecycle.
- Correct the design or migration artifact, then repeat both fresh-install and upgrade rehearsals.
- Never solve test failures by granting the runtime role administrator or migration privileges.

### Application rollback after baseline objects exist

- Revert the application deployment independently while preserving compatible additive database objects.
- Do not automatically drop `btree_gist`, enum types, trigger functions, role definitions, or EF migration history. Existing or later application objects may depend on them.
- Do not disable RLS or weaken policies as an application rollback workaround.

### Migration rollback

- A destructive EF `Down` that drops the shared extension, approved types, or reusable functions is **not the default rollback path**.
- Any removal requires a separate review verifying no database object or application version depends on each object, the exact target, backup/recovery readiness, and required privileges. Removal requires explicit approval before code generation or execution.
- For a persistent migration failure after partial state, inspect the target catalog and transaction outcome before remediation. Prefer a reviewed forward correction where dependencies or shared objects exist.

## 6. Disposable Verification Checklist

### Target and identities

- [ ] Disposable PostgreSQL version and database name are explicitly recorded.
- [ ] Fresh-install and current-migration-head upgrade rehearsals use isolated databases.
- [ ] Provisioning, migration, seed/cleanup, and runtime verification identities are separate.
- [ ] Runtime assertions confirm the actual authenticated PostgreSQL role.
- [ ] No credential or complete connection string appears in logs or versioned artifacts.

### Roles and extension

- [ ] `maa_chhatralaya_app` is not superuser and cannot bypass RLS.
- [ ] Runtime role cannot assume privileged roles, manage roles or schema, delete/truncate business data, disable triggers, or modify policies.
- [ ] `maa_chhatralaya_migrator` is distinct from runtime and can execute only the reviewed migration operations.
- [ ] `PUBLIC`, role membership, object ownership, schema privileges, and default privileges have been checked.
- [ ] `btree_gist` exists in the approved schema and version; the migration does not remove it.

### Enum catalogue and migration effects

- [ ] Exactly 35 enum types exist in `public`.
- [ ] Each type name and label sequence exactly matches the approved DDS §7.2 / PRD Appendix K Part 2 manifest.
- [ ] Existing matching types are adopted only after exact verification; mismatch and unexpected-schema tests stop safely.
- [ ] No legacy business columns were converted to enums.
- [ ] No legacy business tables, columns, constraints, or data were otherwise changed.
- [ ] The expected EF migration-history entry appears only after successful completion.

### Tenant context and RLS

- [ ] Positive validated tenant identity is bound before the first tenant-scoped query in an explicit transaction.
- [ ] Missing, malformed, and out-of-range context grants no tenant access.
- [ ] Context is absent after both commit and rollback when the same physical connection is reused.
- [ ] With two test tenants, the runtime role reads and writes its tenant's rows and cannot see or modify the other tenant's rows.
- [ ] Foreign-tenant insert and tenant reassignment are rejected; stored state is checked afterward.
- [ ] Test policy has both RLS enabled and forced.
- [ ] No caller-settable platform bypass is present.

### Trigger contracts and acceptance

- [ ] A test row starts at `row_version = 1`.
- [ ] A successful update increments the version exactly once.
- [ ] A rolled-back update leaves the stored version unchanged.
- [ ] Append-only test relation accepts the authorized insert.
- [ ] Update and delete fail due to the trigger when tested by a controlled identity that otherwise has row-level mutation permission.
- [ ] Runtime grants deny update, delete, and truncate as required, independently of trigger behavior.
- [ ] Fresh-install and upgrade verification produce equivalent approved baseline objects.
- [ ] Verification results identify database, PostgreSQL version, migration identity, runtime identity, and catalog checks performed.
- [ ] Results do not claim a persistent environment has been inspected, migrated, or accepted.

## 7. Review and Approval Gate

Before migration generation, reviewers must approve:

1. The pre-implementation decisions, including the 35-type enum scope and exact role names.
2. The single-migration object list and the separation of database provisioning, runtime tenant-context wiring, and RLS template verification.
3. Fresh-install and upgrade preflight behavior for an existing or incompatible extension/type.
4. Non-destructive rollback as the default and the separate approval gate for any persistent removal or execution.
5. The restricted-role disposable verification checklist and its identity separation.

Approval of this design authorizes preparation of migration artifacts for review only. Persistent database execution remains a separate approval.
