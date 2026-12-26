# PostgreSQL module migration

One database (`fydahealth`), one schema per module. Each module DbContext keeps its own
migrations history table at `<schema>.__ef_migrations_history`, and the app connects as
the dedicated role `fyda_app`. Connection strings stay in user secrets or the
`ConnectionStrings__FydaHealth` environment variable.

| Phase | Schema | Status | Tables |
| --- | --- | --- | --- |
| 1 | `core` | Done | `facilities`, `staff_members`, `system_policies` |
| 2 | `pharmacy` | Done | `drugs`, `drug_versions` |
| 3 | `prescriptions` | Done | `prescriptions`, `prescription_items`, `dispensations`, `dispensation_items`, `medication_schedules`, `audit_outbox` |
| 4 | `identity`, `audit` | Done | `staff_users`, `patients`, `consent_requests`, `consent_grants`, `otp_challenges`, `otp_send_windows`, `patient_identities`; `audit_events` |
| 5 | `clinical` | Done | `facility_histories`, `encounters`, `visit_vitals`, `clinical_entries`, `addenda`, `visit_attachments`, `clinical_audit_logs` |
| 6 | `laboratory` | Done | `lab_orders`, `lab_results` |
| 7 | `audit` (alerts/exports), `portal` | Pending | Notifications and patient portal state |
| 8 | all | Pending | Hardening and cleanup |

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
  `AuditService` still keeps alert/export state in memory until Phase 7; the patient
  portal access log reads persisted identity events through `IAuditLogReader`.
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
  verifies the clinical chain; alert/export state remains in memory until Phase 7.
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
- Notification delivery still uses the in-memory store until Phase 7; only notification
  records are transient across restarts.

Dev seed is idempotent: six staff users (phone numbers `0911000001`-`0911000006`) and two
patients are inserted only when missing. Integration test runs should remove runtime rows
from `identity` (`consent_*`, `otp_*`, `patient_identities`), `audit`, `clinical.*`,
`laboratory.*`, and any synthetic `prescriptions.*` test data, and leave the seed.
