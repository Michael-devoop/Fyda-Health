# PostgreSQL module migration

One database (`fydahealth`), one schema per module. Each module DbContext keeps its own
migrations history table at `<schema>.__ef_migrations_history`, and the app connects as
the dedicated role `fyda_app`. Connection strings and the JWT signing key stay in user
secrets or environment variables (`ConnectionStrings__FydaHealth`, `Jwt__SigningKey`).

| Phase | Schema | Status | Tables |
| --- | --- | --- | --- |
| 1 | `core` | Done | `facilities`, `staff_members`, `system_policies` |
| 2 | `pharmacy` | Done | `drugs`, `drug_versions` |
| 3 | `prescriptions` | Done | `prescriptions`, `prescription_items`, `dispensations`, `dispensation_items`, `medication_schedules`, `audit_outbox` |
| 4 | `identity`, `audit` | Done | `staff_users`, `staff_refresh_tokens`, `patients`, `consent_requests`, `consent_grants`, `otp_challenges`, `otp_send_windows`, `patient_identities`; `audit_events` |
| 5 | `clinical` | Done | `facility_histories`, `encounters`, `visit_vitals`, `clinical_entries`, `addenda`, `visit_attachments`, `clinical_audit_logs` |
| 6 | `laboratory` | Done | `lab_orders`, `lab_results` |
| 7 | `audit` (alerts/exports), `clinical` (notifications), `portal` | Done | `audit_alerts`, `audit_exports`, `clinical_notifications`, `notifications`, `patient_preferences`, `patient_devices` |
| 8 | all | Done | `HardenSchemaConstraints` in each module history plus cleanup/config hardening |

## PostgreSQL integration test database

PostgreSQL integration tests run against a dedicated `fydahealth_test` database and read
their connection string from `ConnectionStrings__FydaHealthTest` or the test project's user
secret `ConnectionStrings:FydaHealthTest`. If neither is configured, those tests are
skipped locally; CI always supplies the connection string and starts a `postgres:18`
service container.

The fixture refuses any database name that does not end in `_test`. At startup it drops
and recreates all eight module schemas, applies every module migration to the empty
database, and checks the EF model has no pending changes. Between tests it truncates every
module table while keeping the migrated schema. The suite also verifies legacy staff/token
backfill from the pre-membership migration, PostgreSQL check/partial-unique constraints,
row-lock serialization for refresh-token rotation and OTP issuance, clinical/laboratory
array/bytea/transaction persistence, and audit/notification/portal state.

Create the local test database once as a PostgreSQL superuser (it must be separate from
`fydahealth`; the fixture destroys its module schemas):

```sql
CREATE DATABASE fydahealth_test OWNER fyda_app;
```

Then configure the test connection string without committing it:

```powershell
dotnet user-secrets set "ConnectionStrings:FydaHealthTest" "Host=localhost;Port=5432;Database=fydahealth_test;Username=fyda_app;Password=<fyda_app-password>" --project tests/FydaHealth.Api.Tests/FydaHealth.Api.Tests.csproj
dotnet test tests/FydaHealth.Api.Tests/FydaHealth.Api.Tests.csproj

# or per shell:
$env:ConnectionStrings__FydaHealthTest = "Host=localhost;Port=5432;Database=fydahealth_test;Username=fyda_app;Password=<fyda_app-password>"
dotnet test tests/FydaHealth.Api.Tests/FydaHealth.Api.Tests.csproj
```

CI (`.github/workflows/ci.yml`) runs the same suite against a disposable
`postgres:18` service container with `POSTGRES_USER=fyda_app` and
`POSTGRES_DB=fydahealth_test`; the password in that workflow is CI-only and is never used
for local or production databases.

## Phase 4 conventions

- Enums that are part of API/schema contracts (`ConsentScope`, `ConsentStatus`,
  `ConsentRequestStatus`, `OtpPurpose`) are stored as `text`; timestamps are
  `timestamp with time zone`; Fayda IDs and phone numbers are stored as entered plus a
  digits-only normalized column with a unique index for exact lookup.
- Consent request transitions (`TryBegin*`, `Complete*`, `Finish*`) run in a transaction
  that locks the request row with `SELECT ... FOR UPDATE`. OTP verification locks the
  challenge row, and OTP issuance locks the per-phone send window row, so replays, wrong
  attempt lockout, and the send limit stay correct under concurrency and restarts.
- A verified Fayda subject resolves to a stable internal patient id through
  `identity.patient_identities`.
- `audit.audit_events` is append-only and stores both identity/consent events emitted via
  `IAuditLogger` (`source = identity-consent`) and module-to-module ingested events.
  Alerts and export metadata persist in the `audit` schema (Phase 7); the patient portal
  access log reads persisted identity events through `IAuditLogReader`.
- `ActorContext` treats the host's `Admin` role as `SuperAdmin` so clinical-record
  super-admin checks match JWT roles.
- Staff refresh tokens are opaque 256-bit values stored only as SHA-256 hashes in
  `identity.staff_refresh_tokens` (`AddStaffRefreshTokens` and
  `AddStaffRefreshTokenGraceAndSnapshots` migrations); raw tokens are never persisted or
  logged. Raw values are derived server-side with HMAC-SHA256 from the signing key and the
  token row id so a grace-window replay can return the same rotated pair without storing
  the raw token. Each token stores a role and facility snapshot; refresh rejects and
  revokes the account's tokens if either changed. Each token is single-use: refresh locks
  the row with `SELECT ... FOR UPDATE`, marks it used and issues a replacement in the same
  family. For `Jwt:RefreshTokenGraceSeconds` (default 15, allowed 10-30) a duplicate
  refresh returns the same replacement access/refresh pair; reuse after that window
  revokes the whole family and records a `staff.refresh` audit event. Expired, revoked,
  unknown, or inactive-staff tokens are rejected. Logout revokes the presented session
  family and records `staff.logout`; password reset and staff deactivation, role, or
  facility changes revoke all refresh tokens for the staff account.

## Backlog

- Migrate staff refresh-token transport to an `HttpOnly`, `Secure`, `SameSite` cookie scoped
  to `/api/v1/auth/staff` with CSRF/origin protection and server-side session restore.
  Update `/auth/staff/refresh` and `/auth/staff/logout` to read and clear the cookie and
  add cookie-specific tests. Until then the frontend keeps refresh tokens in memory only
  (never `localStorage`, `sessionStorage`, or IndexedDB), so a page reload or new tab
  requires signing in again.

## Phase 5 conventions

- `clinical` schema stores facility histories keyed by `(patient_id, normalized_facility_id)`
  (facility IDs are lower-cased for lookup while the original value is retained), visits,
  vitals (`numeric(10,2)` measurements), append-only clinical entries (`text[]` allergies and
  procedures), addenda, immutable attachment bytes (`bytea`), and the hash-chained
  `clinical_audit_logs`. All module FKs are `Restrict`.
- Entry and audit log sequences are globally monotonic. Writes run in a transaction under
  PostgreSQL advisory transaction locks (`pg_advisory_xact_lock`) for `entry-chain`,
  `audit-chain`, and per-patient/facility history; visit mutations also lock the encounter
  row with `SELECT ... FOR UPDATE`. The `sequence` unique indexes back-stop the chains.
- SHA-256 chain hashes use UTC timestamps truncated to PostgreSQL microsecond precision so
  verification still passes after a restart. `AuditService` merges persisted `audit.audit_events`
  with `clinical.clinical_audit_logs` through an `IDbContextFactory<ClinicalDbContext>` and
  verifies the clinical chain; alert and export state is persisted in the `audit` schema
  (Phase 7).
- `identity.patients` and `identity.consent_grants` are canonical. `Intake.Models.Patient`
  and `PatientConsent` are removed; clinical patient registration/reads use `IPatientStore`
  and consent checks use `IConsentChecker`. A canonical grant record for a patient/facility
  is authoritative (revoked or expired records deny even an asserted caller); when no record
  exists for a Guid facility, the actor's asserted consent remains the legacy fallback.

## Phase 6 conventions

- Laboratory orders/results are persisted in the `laboratory` schema instead of the
  in-memory store. Every lab write locks the clinical encounter row first, then the lab
  order or result row where needed (`SELECT ... FOR UPDATE`), keeping visit status,
  order status, result submission, and cancellation serialized across requests and
  restarts. Clinical and laboratory contexts share one PostgreSQL connection and
  transaction per write, so visit/audit changes and lab rows commit atomically.
- `lab_results.order_id` has a partial unique index where `correction_of_result_id IS NULL`
  (one initial result per order) and `correction_of_result_id` has a partial unique index
  where it is not null (one correction per result); a check constraint prevents a result
  from correcting itself. Corrections insert a new hash-stamped row and leave the
  original untouched.
- Legacy `/api/...` routes and `/api/v1/...` laboratory routes read/write the same
  persisted tables. FHIR `Observation` merges persisted vitals and persisted lab results.
  FHIR `MedicationRequest` and `MedicationDispense` project persisted prescriptions and
  dispensations through `IMedicationReadService` without copying state into the
  laboratory or clinical schemas.
- Notification delivery and clinical notification events persist in PostgreSQL from
  Phase 7 onward; see the Phase 7 conventions below.

## Phase 7 conventions

- Suspicious ingested audit events and their auto-alerts are inserted in one transaction;
  `audit_alerts.related_event_id` references `audit_events.id` with `Restrict`. Alert
  updates persist status, assignee, resolution note, `updated_at_utc`, and `resolved_at_utc`.
  Export requests persist metadata in `audit_exports` with a stable
  `/api/v1/audit/exports/{exportId}/download` URL. `AuditService` creates short-lived
  contexts through `IDbContextFactory<AuditDbContext>`.
- Clinical notification events (doctor queue, routed visit, lab result ready) are stored in
  `clinical.clinical_notifications` with the `NotificationType` as text and a `Restrict`
  foreign key to `clinical.encounters`. They are added to the same write transaction as
  the visit/lab action that raises them, so status, audit chain, and notification commit
  atomically. `InMemoryStore` is removed.
- `portal.notifications` stores notifications ingested by other modules plus the patient's
  read timestamp; `portal.patient_preferences` stores per-patient language/notification/
  timezone preferences; and `portal.patient_devices` stores registered patient devices.
  Portal writes use `IDbContextFactory<PortalDbContext>`; preference creation retries once
  on a concurrent insert conflict. `InMemoryPortalStore` is removed.

## Phase 8 conventions

- Production contains no in-memory persistence or test doubles (including the removed
  Prescription demo peer stubs). The test-only fakes (`InMemoryOtpService`, in-memory
  patient/consent/staff stores and audit logger) live in
  `tests/FydaHealth.Api.Tests/Fakes`; the API project no longer references
  `Microsoft.EntityFrameworkCore.InMemory`.
- Single-host wiring uses production in-process peer adapters for Prescription consent,
  visits/allergies, audit, and notifications, plus Pharmacy catalog audit. Consent checks
  read canonical active grants for the staff member's facility and `Prescriptions` scope
  on every request (never cached). Visit/allergy reads use the clinical database and
  identity seams; audit writes go to `AuditService` with outbox fallback/flush;
  notifications go to `NotificationService` and persist in `portal.notifications`.
- `GET /api/v1/consents/check?patientId=&staffId=&purpose=` is the authenticated internal
  consent-check contract used by the optional HTTP client. It returns `{ permitted }`
  for the calling staff member and is fail-closed on unknown scope, inactive staff, or
  missing/expired/revoked grants.
- No JWT signing key is committed. `JwtOptions` and `ConsentOptions` are bound and
  DataAnnotations-validated at startup; provide `Jwt:SigningKey` (32+ bytes) through user
  secrets or the `Jwt__SigningKey` environment variable. `Authorization:FailClosed` defaults
  to `true` in `appsettings.json`/`Program.cs`; `appsettings.Development.json` overrides it
  to `false` for local development only. JWT claims are the only identity source in every
  environment; spoofable `X-*` headers and body actor IDs are ignored. Swagger is
  Development-only.
- Each `HardenSchemaConstraints` migration adds PostgreSQL `ck_*` check constraints as a
  defense-in-depth backstop to service/API validation: canonical status/enum values,
  positive/range numeric invariants, non-blank required text, valid Fayda/phone digit
  normalization, OTP send-window counts, consent/OTP date ordering, prescription quantity
  and refill relationships, medication schedule date ordering, vitals ranges and blood
  pressure ordering, attachment byte-size/content-length agreement, and portal
  preference/device/notification required fields. Controllers reject corresponding invalid
  notification channels/blank titles or bodies, blank preferences, invalid alert statuses,
  and blank audit actions with `400` before they reach the database.
- `OtpVerificationResult` carries the challenge's normalized `PhoneNumber`.
  `PatientPortalService.ConfirmPhoneChangeAsync` requires it to match the normalized
  `NewPhone` in the confirmation request, so an OTP issued for one number cannot change a
  patient's phone to another number. Normalization/validation happens before creating or
  consuming the OTP challenge.
- Development seeding checks each default system policy independently, so startup is
  idempotent per row. Attachment uploads declare an 11 MiB request/form ceiling and reject
  files over 10 MB before copying the stream into memory; service and database checks
  enforce the same 10 MiB limit. The clinical attachment's persisted `size_bytes` must equal
  PostgreSQL `octet_length(content)`.

Dev seed is idempotent: seven staff users (phone numbers `0911000001`-`0911000007`) and two
patients are inserted only when missing. Integration test runs should remove runtime rows
from `identity` (`consent_*`, `otp_*`, `patient_identities`, `staff_refresh_tokens`),
`audit`, `clinical.*`, `laboratory.*`, `portal.*`, and any synthetic `prescriptions.*`
test data, and leave the seed.
