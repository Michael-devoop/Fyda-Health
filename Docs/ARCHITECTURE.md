# FydaHealth Architecture

## Application Layers

```text
HTTP Controllers
      |
      v
Module services (ClinicalRecordsService, AuditService, NotificationService,
                PatientPortalService, identity/consent, pharmacy, prescriptions)
      |
      v
EF Core DbContexts / IDbContextFactory per module
      |
      v
PostgreSQL database `fydahealth` (one schema per module)
```

### Controllers

Controllers define HTTP routes, bind request data, and return the standard `ApiResponse<T>`
envelope for legacy routes (newer `/api/v1` routes use their documented DTO shapes).
Business rules are implemented in services rather than controllers.

Implemented controllers span the core/staff/facility admin, identity/consent/OTP,
clinical records/intake/laboratory/FHIR, pharmacy, prescriptions, audit, notifications,
and patient portal modules (for example `PatientsController`, `VisitsController`,
`ClinicalRecordsController`, `LaboratoryController`, `AuditController`,
`NotificationsController`, and `PatientPortalController`).

### Services

`ClinicalRecordsService` manages:

- Encounters, vitals, routing and doctor queues
- Clinical entries and addenda
- Laboratory orders, results, corrections and cancellations
- Hash-chained clinical audit records and clinical notification events
- Patient history/search, attachments and FHIR reads

`AuditService` ingests module audit events, auto-raises suspicious-activity alerts, merges
persisted audit and clinical-chain queries, and persists export metadata.
`NotificationService` stores patient notifications; `PatientPortalService` manages portal
profile/contact reads, preferences, devices, timeline, prescriptions and access logs.
Identity/consent, staff/facility admin, pharmacy and prescriptions have their own services
and DbContexts. In the single-host deployment, Prescription peer services (consent,
visits/allergies, audit, notifications) and Pharmacy catalog audit are wired through
production in-process adapters; optional HTTP clients remain for split deployment.

### Shared Storage

Each module owns a PostgreSQL schema and EF Core `DbContext` (via `UseModuleDb` with its own
`<schema>.__ef_migrations_history` table). Module FKs are `Restrict`; cross-module identity
is stored as plain Guid columns or reached through module read seams such as
`IMedicationReadService`.

Key schemas:

- `identity` — staff users, hashed single-use staff refresh tokens, patients, consent
  requests/grants, OTP, patient identities
- `core` — facilities, staff members, system policies
- `pharmacy` / `prescriptions` — drug catalog and prescribing/dispensing workflow
- `audit` — append-only audit events, alerts, exports
- `clinical` — facility histories, encounters, vitals, entries, addenda, attachments,
  audit chain, clinical notifications
- `laboratory` — orders, immutable results and corrections
- `portal` — module notifications, patient preferences, registered devices

Writes that maintain chains or workflow state run in PostgreSQL transactions with row
locks or advisory transaction locks. Restarting the process preserves all persisted state;
development startup only ensures seed rows exist. Production contains no in-memory stores
or test doubles; isolated unit-test fakes live in `tests/FydaHealth.Api.Tests/Fakes`, and
the API project no longer references `Microsoft.EntityFrameworkCore.InMemory`. Mobile and
notification transport details are outside production storage.

## Immutability Rules

Clinical entries, addenda, laboratory results, and audit records do not have update or delete API operations.

The following records are represented as immutable C# records:

- `ClinicalEntry`
- `Addendum`
- `LabResult`
- `AuditLog`

Corrections are represented by creating an addendum or a new linked result rather than overwriting an existing record.

Lab orders and encounter status are stateful workflow records. They are changed only through explicit service operations:

- Lab order: `Ordered` -> `Completed`
- Lab order: `Ordered` -> `Cancelled`
- Encounter: `Open` -> `AwaitingDoctor` when all lab work is completed or cancelled

## Hashing

SHA-256 is used for clinical-entry, laboratory-result, and audit hashes.

Hash input is deterministic and uses stable field ordering. Audit entries use the following logical field order:

```text
AuditId | Actor | Action | Resource | Timestamp | IP | Result | PrevHash
```

The `PrevHash` value is the hash of the previous audit entry. The first audit entry uses an empty previous hash.

The entire append operation is serialized inside a database transaction using module write
gates and PostgreSQL advisory transaction locks (`entry-chain`, `audit-chain`), so
concurrent requests cannot reference the same previous hash:

1. Acquire the lock/transaction.
2. Read the previous hash from the module table.
3. Build the new record and calculate the new hash.
4. Append and commit atomically.

## Error Handling

`ClinicalRecordException` carries a safe HTTP status code and client-facing message for expected domain failures. `ExceptionHandlingMiddleware` converts it into an RFC 7807 response.

Unexpected exceptions are logged server-side and returned as a generic `500` response without exception details.

## Validation

FluentValidation validators exist for patient, clinical-entry, and addendum requests. Service-level validation is also used because the service layer must remain safe when called outside MVC.

Validation includes:

- Required fields
- Maximum text lengths where applicable
- Non-empty identifiers
- Date-range ordering
- Page and page-size limits
- Encounter and patient existence
- Doctor assignment to encounters
- Duplicate Fayda IDs
- Duplicate laboratory results
- Valid state transitions

Phase 8 adds PostgreSQL `ck_*` check constraints in every module as a defense-in-depth
backstop for canonical enum/status values, numeric/range invariants, required text,
normalized ID/phone shape, consent/OTP date ordering, prescription/refill relationships,
medication schedule ordering, vitals ranges, and attachment size/content agreement.
Controllers reject invalid notification channels or blank titles/bodies, blank preference
values, invalid alert statuses, and blank audit actions with `400` before persistence, so
user input does not surface as a database constraint error.

## Authorization Integration Points

The project contains permission and role constants, including:

- `patients.read`
- `patients.create`
- `encounters.read`
- `encounters.create`
- `labresults.attach`
- `Doctor`
- `LaboratoryTechnician`
- `FacilityAdmin`
- `SuperAdmin`

Authentication and authorization middleware are configured in `Program.cs` using JWT
Bearer tokens and role policies (staff, patient, admin). Clinical service calls pass an
`ActorContext` resolved only from validated JWT claims; spoofable headers and body actor
IDs are ignored in every environment. The service enforces role, facility scope, consent
and OTP checks and records the actor in the audit chain. Legacy clinical routes pass the
same `ActorContext` and enforce the same rules.

## Configuration and Secrets

No JWT signing key is committed. `JwtOptions` and `ConsentOptions` are bound from
configuration and validated with DataAnnotations at startup (`ValidateOnStart`).
Development/local runs supply a signing key of at least 32 bytes through user secrets;
deployed environments supply `Jwt__SigningKey` (and connection strings) through environment
variables or a secret store. `Authorization:FailClosed` defaults to `true` in
`appsettings.json` and `Program.cs`; `appsettings.Development.json` overrides it to `false`
for local development only. JWT claims are the only identity source in every environment.

## Swagger Configuration

Swagger is configured in `Configuration/SwaggerConfiguration.cs`.

The configuration includes:

- API title and version
- XML documentation comments
- JWT Bearer security definition
- Global Bearer security requirement

Swagger middleware and UI are enabled only when `app.Environment.IsDevelopment()`.

## Testing Strategy

The test project is located at `tests/FydaHealth.Api.Tests/FydaHealth.Api.Tests.csproj`.

Current tests cover:

- Clinical note/entry creation, addenda, immutability
- Duplicate laboratory result rejection and encounter status transitions
- Fayda/facility search filters
- Concurrent writes and audit-chain verification
- Identity, consent, OTP and patient-store behavior
- Phase 7 alert/export, notification, portal preference/device persistence
- Phase 8 phone-change OTP phone binding, schema constraint migrations, and cleanup
- Real PostgreSQL integration tests: fresh migrations for every module, pre-membership
  data backfill, database constraints, row-lock concurrency for refresh tokens and OTP,
  and clinical/laboratory/audit persistence through real Npgsql transactions

Run unit tests with:

```powershell
dotnet test tests/FydaHealth.Api.Tests/FydaHealth.Api.Tests.csproj
```

Set `ConnectionStrings__FydaHealthTest` or the test project user secret
`ConnectionStrings:FydaHealthTest` to a dedicated `fydahealth_test` database to run the
PostgreSQL suite locally; CI runs it against a `postgres:18` service container. See
`Docs/DATABASE_MIGRATION.md` for provisioning and safety details.

## Extension Guidance

When adding a new append-only record:

1. Add a model with immutable properties.
2. Add request and response DTOs.
3. Add a service method with validation and a transaction/row-lock-protected write through the module DbContext.
4. Add an audit event for creation and relevant reads.
5. Add a controller route using `ApiResponse<T>`.
6. Add the record to search if it is part of the patient record.
7. Add tests for normal creation, missing references, immutability, duplicate handling, and concurrent access.
8. Document the endpoint in `Docs/API_ENDPOINTS.md`.
