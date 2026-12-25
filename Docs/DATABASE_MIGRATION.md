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
| 5 | `clinical` | Pending | Intake and clinical records |
| 6 | `laboratory` | Pending | Laboratory and legacy/FHIR integration |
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

## Phase 5 handoff: canonical Patient and Consent models

`identity.patients` and `identity.consent_grants` are the canonical patient and consent
records. Until Phase 5 the clinical records module still uses its own synchronous
in-memory `Intake.Models.Patient` and `Intake.Models.PatientConsent` models. During
Phase 5, when the clinical store moves to PostgreSQL:

1. Replace `Intake.Models.Patient` usage with the identity patient store / canonical
   patient record (map `PatientId` to `Patient.Id`) and `Intake.Models.PatientConsent`
   checks with `IConsentChecker` / `identity.consent_grants`.
2. Remove the duplicate Intake patient/consent models and adapt clinical DTO mapping and
   tests to the canonical IDs.
3. Move the clinical hash-chained audit log into the `clinical` (or audit) schema while
   keeping `AuditService` merge/count behavior.

Dev seed is idempotent: six staff users (phone numbers `0911000001`-`0911000006`) and two
patients are inserted only when missing. Integration test runs should truncate runtime
tables (`consent_*`, `otp_*`, `patient_identities`, `audit_events`) and leave the seed.
