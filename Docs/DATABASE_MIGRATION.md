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
| 4 | `identity`, `audit` | Done | `staff_users`, `patients`, `consent_requests`, `consent_grants`, `otp_challenges`, `otp_send_windows`, `patient_identities`; `audit_events` |
| 5 | `clinical` | Done | `facility_histories`, `encounters`, `visit_vitals`, `clinical_entries`, `addenda`, `visit_attachments`, `clinical_audit_logs` |
| 6 | `laboratory` | Done | `lab_orders`, `lab_results` |
| 7 | `audit` (alerts/exports), `clinical` (notifications), `portal` | Done | `audit_alerts`, `audit_exports`, `clinical_notifications`, `notifications`, `patient_preferences`, `patient_devices` |
| 8 | all | Done | `HardenSchemaConstraints` in each module history plus cleanup/config hardening |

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

- Production contains no in-memory persistence or test doubles. The test-only fakes
  (`InMemoryOtpService`, in-memory patient/consent stores and audit logger) moved to
  `tests/FydaHealth.Api.Tests/Fakes`; `InMemoryStaffUserStore` was removed and the API
  project no longer references `Microsoft.EntityFrameworkCore.InMemory`.
- No JWT signing key is committed. `JwtOptions` and `ConsentOptions` are bound and
  DataAnnotations-validated at startup; provide `Jwt:SigningKey` (32+ bytes) through user
  secrets or the `Jwt__SigningKey` environment variable. `Authorization:FailClosed` defaults
  to `true` in `appsettings.json`/`Program.cs`; `appsettings.Development.json` overrides it
  to `false` for local fake-header development. Swagger is Development-only.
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

Dev seed is idempotent: six staff users (phone numbers `0911000001`-`0911000006`) and two
patients are inserted only when missing. Integration test runs should remove runtime rows
from `identity` (`consent_*`, `otp_*`, `patient_identities`), `audit`, `clinical.*`,
`laboratory.*`, `portal.*`, and any synthetic `prescriptions.*` test data, and leave the
seed.
