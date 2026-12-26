# FydaHealth API Endpoints — Dev 3 (Intake, Clinical Records, Laboratory, FHIR)

Canonical v1 paths start with `/api/v1`; FHIR starts at `/fhir/R4`. Operational check:
`GET /health` → `200 {"status":"ok"}`.

Conventions (from the endpoint list):

- **Consent = Yes** endpoints require the right role, the right facility, and a valid
  patient consent for that facility (FR-420). See *Actor, role, facility and consent*.
- Patients only ever see their own data (no patient-facing Dev 3 endpoint exists;
  portal reads belong to Dev 5 and consume `GET /patients/{patientId}/history` data
  shapes via its own module).
- **A Fayda ID (FAN) never appears in a URL** — URLs end up in logs. Patients are
  addressed by internal `patientId` (Guid) in paths; a FAN may only be sent in a
  request **body** (e.g. intake) where it is matched against the stored patient.
- Clinical records have **no PUT or DELETE**. Corrections are new entries: addenda
  for findings (FR-404) and new linked results for lab values (FR-413).
- Enums serialize as strings (`Open`, `InQueue`, `AwaitingDoctor`, `Closed`, …).
- Errors are RFC 7807 problem details: `400` validation, `403` role/facility/consent,
  `404` unknown patient/visit/entry/order/result/attachment, `409` state conflicts
  (duplicate result, sealed visit, already sealed/corrected, duplicate Fayda ID).
- Successful responses use the legacy envelope `{"success":true,"data":…}`.
  FHIR endpoints return bare FHIR resources/Bundles (`application/fhir+json`).

## Actor, role, facility and consent (Dev 1/2 integration seam)

Dev 1 (identity/consent) and Dev 2 (staff/facilities) are not merged into this branch,
so the caller is resolved per request in `Common/ActorContext.cs`, in this order:

1. JWT claims when a principal exists (`sub`, `role`, `facility_id`, …).
2. Dev headers: `X-Actor-Id` (or `X-User-Id`/`X-Staff-Id`/`X-Doctor-Id`/…), `X-Role`,
   `X-Facility-Id`, `X-Consent` (`true`/`false`), `X-Otp-Verified` (`true`/`false`).
3. Identity/consent fields in the request body (`authorId`, `doctorId`, `nurseId`,
   `technicianId`, `consentGranted` (nullable), `otpVerified` (nullable), `otpCode`).

Rules enforced in `ClinicalRecordsService` on every Consent = Yes endpoint:

- **Role**: an explicitly supplied role outside the endpoint's allowed set → `403`.
  Role spellings are normalised (`LabTechnician` = `LaboratoryTechnician` = `lab tech`, …).
- **Facility**: `X-Facility-Id` (or the body's facility) must match the visit's facility
  → otherwise `403`. Super admin is exempt from facility scope (audited instead).
- **Consent**, checked fresh each request (FR-905), in precedence order:
  1. A `PatientConsent` record for (patient, facility) in the store is authoritative:
     active → granted; revoked/expired → **denied even if the caller asserts consent**.
  2. Otherwise the caller's assertion (header or `consentGranted` body field) applies;
     an explicit `false` beats a header `true` (fail closed on conflict).
  3. No information at all → legacy dev mode (allowed, still audited) so the module can
     run before Dev 1 merges. `"Authorization": { "FailClosed": true }` is the default in
     `appsettings.json`/`Program.cs`; `appsettings.Development.json` overrides it to `false`
     for local fake-header development. With fail-closed enabled, unknown role/consent/OTP
     becomes a `403`.
- **OTP/Fayda at intake (FR-414)**: `faydaId` in the body must match the patient's stored
  Fayda ID (`403` on mismatch); `otpVerified:false` / `X-Otp-Verified:false` without an
  `otpCode` → `403`. The visit stamps `faydaVerified`, `otpVerified`, `consentVerified`.
- Every read/write of patient data appends a hash-chained audit entry (FR-105/FR-901);
  audit resources use internal Guids only, never a FAN.

## Intake

| Method | Endpoint | Who | Consent | Requirements |
|---|---|---|---|---|
| POST | `/api/v1/patients` | Nurse | — | registration seam until Dev 1 merges (FR-109 base data; `409` on duplicate Fayda ID) |
| GET | `/api/v1/patients/{patientId}` | Nurse, Doctor, Lab technician, Pharmacist, Super admin | — | patient lookup by internal id |
| GET | `/api/v1/patients/{patientId}/facility-history?facilityId=` | Nurse, Doctor | Yes | FR-414, FR-415 |
| POST | `/api/v1/intake/visits` | Nurse, Doctor | Yes | FR-401, FR-414, FR-415, FR-416, FR-420 |
| POST | `/api/v1/visits/{visitId}/vitals` | Nurse, Doctor | Yes | FR-405, FR-417 |
| POST | `/api/v1/visits/{visitId}/route` | Nurse | Yes | FR-416, FR-418 |
| GET | `/api/v1/doctors/me/queue` | Doctor | Yes* | FR-418 |
| GET | `/api/v1/doctors/{doctorId}/queue` | Doctor (own queue only) | Yes* | FR-418 |

\* Queues/worklists filter out patients whose consent is denied rather than failing
the whole list; a doctor asking for another doctor's queue gets `403`.

- `GET …/facility-history` is read-only: `exists:false` (with `historyId:null`) means
  intake must create the history. `facilityId` defaults to the caller's facility header.
- `POST /intake/visits` body: `patientId` **or** `faydaId` (body only), `facilityId`,
  `reason` (required), optional `doctorId` (pre-chosen), `otpCode`/`otpVerified`,
  `consentGranted`. Creates the (patient, facility) history only if none exists
  (FR-415; response `isNewFacilityHistory` + `facilityHistoryId`), each facility keeps
  its own history (FR-420). Returns `201` with the visit.
- `POST …/vitals` accepts `weightKg`, `heightCm`, `bpSystolic`/`bpDiastolic` **or**
  `bloodPressure:"120/80"`, `temperatureC`, `pulseBpm`, `oxygenSaturationPct`
  (aliases `weight`, `height`, `temperature`, `pulse`, `oxygen`/`spo2` also work).
  Ranges are validated (e.g. SpO₂ ≤ 100, systolic > diastolic) → `400`.
- `POST …/route` sets the chosen doctor, moves the visit to `InQueue`, stamps
  `routedAt`/router, and records a doctor notification event persisted in
  `clinical.clinical_notifications` (Dev 5 owns delivery and the portal APIs).

Visit status flow: `Open` → routing → `InQueue` → all lab orders done → `AwaitingDoctor`
→ seal → `Closed`. A doctor may also be pre-chosen at intake (FR-416).

## Clinical records

| Method | Endpoint | Who | Consent | Requirements |
|---|---|---|---|---|
| GET | `/api/v1/visits/{visitId}` | Nurse, Doctor, Lab technician | Yes | FR-401 (visit + vitals + entries + lab + attachments) |
| POST | `/api/v1/visits/{visitId}/entries` | Doctor | Yes | FR-402, FR-403, FR-405 |
| POST | `/api/v1/entries/{entryId}/addenda` | Doctor | Yes | FR-404 |
| POST | `/api/v1/visits/{visitId}/seal` | Doctor (visit's doctor) | Yes | FR-403 |
| GET | `/api/v1/patients/{patientId}/history?from=&to=&facility=&type=&author=&page=&pageSize=` | Nurse, Doctor, Lab technician, Super admin (audited) | Yes | FR-406, FR-407, FR-420 |
| POST | `/api/v1/visits/{visitId}/attachments` | Doctor, Lab technician | Yes | FR-409 |
| GET | `/api/v1/attachments/{attachmentId}` | Doctor, Lab technician | Yes | FR-409 |

- Entry body: `type`, `content`, optional `diagnosisCode` (ICD-10, validated and
  normalised to upper-case, e.g. `j06.9` → `J06.9`; invalid → `400`), `diagnosisDescription`,
  `allergies[]`, `procedures[]`, `authorId`, `facilityId`. At least one of content /
  diagnosis / allergies / procedures is required. Each entry is stamped with author,
  facility and trusted time and hash-chained to the previous entry (FR-403/FR-405);
  there is no edit/delete path.
- Addenda link to the original entry and never modify it (FR-404). Addenda are still
  accepted after sealing; new entries, vitals, lab orders/results and attachments are
  refused with `409` once sealed.
- `POST …/seal` (body optional: `sealedBy`) seals the visit; only the visit's assigned
  doctor may seal; sealing twice → `409`.
- History returns paged items (`recordType` = entry type / `Addendum` / `LabResult` /
  `Vitals`) across facilities, filterable by date range, `facility`, `type` and `author`
  (FR-406/FR-407). When consent records exist, only actively-consented facilities are
  returned unless the caller asserts a fresh grant; asking explicitly for a
  non-consented `facility` → `403`. Super admin reads are audited as
  `SuperAdminHistoryRead`. **Dev 4/5 note:** allergies for prescription checks live on
  `Diagnosis` entries (`allergies[]`); visits/history for the portal are the `VisitDto`
  and history-item shapes above.
- Attachments: `multipart/form-data` with field `file` (optional `uploadedBy`), max
  10 MB, stored once with its SHA-256; download returns the exact bytes. No update/delete.
  The upload endpoint enforces an 11 MiB request/form ceiling and rejects files over
  10 MB with `400` before buffering the file; PostgreSQL also checks stored size/content.

## Laboratory

| Method | Endpoint | Who | Consent | Requirements |
|---|---|---|---|---|
| POST | `/api/v1/visits/{visitId}/lab-orders` | Doctor (visit's doctor) | Yes | FR-419 |
| GET | `/api/v1/lab-orders?status=` | Lab technician | Yes* | FR-419 |
| GET | `/api/v1/visits/{visitId}/lab-results` | Doctor, Lab technician | Yes | FR-419 |
| POST | `/api/v1/lab-orders/{orderId}/results` | Lab technician | Yes | FR-411, FR-412, FR-419 |
| POST | `/api/v1/lab-results/{resultId}/corrections` | Lab technician | Yes | FR-413 |

- A lab technician **cannot open a visit** (intake refuses the role — FR-411) and a
  doctor cannot submit a result. Submitting a result stamps technician/facility/time,
  completes the order, notifies the ordering doctor, and **never modifies doctor
  entries** (FR-412). A second result for the same order → `409`; use a correction.
- Corrections create a **new** result with `correctionOfResultId` + `reason`; the
  original is preserved and reported with `isSuperseded:true`. Correcting an already
  corrected result → `409` (correct the latest instead). Corrections are accepted even
  on sealed visits (they are addenda-like); new results are not.

## FHIR R4 (later stage, Dev 3)

Base `/fhir/R4` (the bare `/fhir/…` aliases from the endpoint table also work).
Resource ids are internal Guids; `?patient=` takes an internal patient id, never a FAN.

| Method | Endpoint | Who | Consent | Source |
|---|---|---|---|---|
| GET | `/fhir/R4/Patient/{id}` | System integration, Super admin | Yes | patient record (Fayda ID only inside the body's `identifier`) |
| GET | `/fhir/R4/Encounter?patient=` | System integration, Super admin | Yes | visits (`Open`/`InQueue`→`arrived`/`in-progress`, `Closed`→`finished`) |
| GET | `/fhir/R4/Observation?patient=` | System integration, Super admin | Yes | vitals as LOINC Observations + lab results as laboratory Observations |
| GET | `/fhir/R4/MedicationRequest?patient=` | System integration, Super admin | Yes | persisted prescriptions/items as `MedicationRequest` resources |
| GET | `/fhir/R4/MedicationDispense?patient=` | System integration, Super admin | Yes | persisted dispensation items as `MedicationDispense` resources |

Searches return a `Bundle` (`total`, self `link`, `entry[].resource`).

## Legacy routes (kept working, superseded by `/api/v1` above)

`POST /api/encounters`, `POST|GET /api/encounters/{id}/notes`, `GET /api/notes/{id}`,
`POST|GET /api/notes/{id}/addenda`, `POST /api/encounters/{id}/lab-orders`,
`GET /api/lab-orders`, `POST /api/lab-orders/{id}/results`, `POST /api/lab-orders/{id}/cancel`,
`GET /api/records/search`, `GET /api/audit-logs…`. These call the same service without an
actor context (trusted internal calls) and exist for the pre-existing tests/clients.

## Request/response examples

Open a visit (nurse, Fayda + OTP verified at intake, consent asserted):

```http
POST /api/v1/intake/visits
X-Actor-Id: nurse-1
X-Role: Nurse
X-Facility-Id: facility-1
X-Consent: true
X-Otp-Verified: true
Content-Type: application/json

{"patientId":"<guid>","faydaId":"FAYDA-00000001","facilityId":"facility-1","reason":"fever","doctorId":"doctor-1"}
```

```json
{"success":true,"data":{"visitId":"<guid>","patientId":"<guid>","facilityId":"facility-1","doctorId":"doctor-1","reason":"fever","status":"Open","isNewFacilityHistory":true,"faydaVerified":true,"otpVerified":true,"consentVerified":true}}
```

Record a coded diagnosis entry (doctor):

```http
POST /api/v1/visits/<visitId>/entries
X-Actor-Id: doctor-1
X-Role: Doctor
X-Facility-Id: facility-1
X-Consent: true

{"type":"Diagnosis","diagnosisCode":"J06.9","diagnosisDescription":"Acute URI","allergies":["penicillin"]}
```

Refused cases return problem details, e.g. lab technician opening a visit → `403`,
explicit consent refusal → `403`, entry after sealing → `409`,
`GET /api/v1/patients/FAYDA-00000001/history` → `404` by design (no FAN in URLs).

## Run and test

```powershell
dotnet user-secrets set "Jwt:SigningKey" "<development-or-local-secret-of-at-least-32-bytes>" --project FydaHealth.Api.csproj
dotnet run --launch-profile http          # http://localhost:5211, Swagger in Development only
dotnet test tests/FydaHealth.Api.Tests/FydaHealth.Api.Tests.csproj
```

No JWT signing key is checked in; production must supply `Jwt:SigningKey` through user
secrets or environment variables. `Authorization:FailClosed` defaults to `true`; the
Development settings override it to `false` for local fake-header development.

## Persistence

All module state is persisted in the PostgreSQL `fydahealth` database, one schema per
module; restarting the API preserves it. The legacy `InMemoryStore` and
`InMemoryPortalStore` are removed, production contains no in-memory persistence or test
doubles, and the API project no longer references EF Core InMemory. Test fakes live under
`tests/FydaHealth.Api.Tests/Fakes`.

- `identity`: staff users, patients, consent requests/grants, OTP challenges/send windows,
  and Fayda-to-patient identity mappings.
- `core`: facilities, staff members, system policies.
- `pharmacy` and `prescriptions`: drug catalog/versions and prescriptions, dispensations,
  medication schedules, and the audit outbox.
- `audit`: append-only `audit_events` plus persisted `audit_alerts` and `audit_exports`.
- `clinical`: facility histories, encounters, vitals, append-only entries and addenda,
  attachments, the hash-chained clinical audit log, and `clinical_notifications`.
- `laboratory`: orders and immutable results/corrections.
- `portal`: module notifications, patient preferences, and registered patient devices.

Phase 8 hardening adds PostgreSQL check constraints in every module (`HardenSchemaConstraints`)
for status/range/text/date invariants, validates notification channels and required payload
fields before persistence, validates `JwtOptions`/`ConsentOptions` at startup, and binds a
patient's phone-change confirmation to the phone number the OTP was issued for. The
confirmation endpoint returns `400` when the submitted `newPhone` does not match the OTP's
normalized recipient phone.

Development startup seeds six staff users (phone `0911000001`–`0911000006`, password
`Passw0rd!`) and two patients only when missing. Runtime verification rows can be removed
from the module tables while leaving the seed.
