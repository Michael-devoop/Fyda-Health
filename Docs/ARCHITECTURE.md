# FydaHealth Architecture

## Application Layers

```text
HTTP Controllers
	  |
	  v
ClinicalRecordsService / PatientService
	  |
	  v
Singleton InMemoryStore
	  |
	  v
Lists of immutable or state-controlled domain records
```

### Controllers

Controllers define HTTP routes, bind request data, and return the standard `ApiResponse<T>` envelope. Business rules are implemented in services rather than controllers.

Implemented controllers:

- `PatientsController`
- `EncountersController`
- `ClinicalRecordsController`
- `LabOrdersController`
- `AuditLogsController`
- `RecordsController`

### Services

`PatientService` manages patient registration and retrieval.

`ClinicalRecordsService` manages:

- Encounters
- Clinical entries
- Addenda
- Laboratory orders
- Laboratory results
- Audit records
- Patient history
- Record search

### Shared Storage

`InMemoryStore` is registered as a singleton in dependency injection. It contains the shared collections:

- `Patients`
- `Encounters`
- `ClinicalEntries`
- `Addenda`
- `LabOrders`
- `LabResults`
- `AuditLogs`

All service operations use `SyncRoot` when reading or writing collections. This ensures that concurrent requests see a consistent state and that audit-chain writes are serialized.

The storage is intentionally non-persistent. Restarting the process clears all data.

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

The entire append operation is performed while holding the storage lock:

1. Read the previous hash.
2. Build the new record.
3. Calculate the new hash.
4. Append the record.

This prevents concurrent requests from referencing the same previous hash.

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

Authentication and authorization middleware are not currently present. Supplied actor identifiers are therefore recorded for audit purposes but are not independently authenticated.

When authorization is introduced, policies should be attached to controller actions and the service should receive the authenticated actor and facility scope from `HttpContext.User`, rather than trusting request-body identity fields.

Consent validation should be added before cross-facility history reads once a consent model and service exist.

## Swagger Configuration

Swagger is configured in `Configuration/SwaggerConfiguration.cs`.

The configuration includes:

- API title and version
- XML documentation comments
- JWT Bearer security definition
- Global Bearer security requirement

Swagger middleware is enabled in `Program.cs` without a Development-only condition, so it is available in all configured environments. Production deployments should protect or disable Swagger according to the deployment security policy.

## Testing Strategy

The test project is located at `Tests/FydaHealth.Api.Tests.csproj`.

Current tests cover:

- Note creation and retrieval
- Addendum creation
- Preservation of original note content
- Duplicate laboratory result rejection
- Encounter status transition after result submission
- Fayda and facility search filters
- Concurrent writes and audit-chain verification

Run tests with:

```powershell
dotnet test Tests/FydaHealth.Api.Tests.csproj
```

## Extension Guidance

When adding a new append-only record:

1. Add a model with immutable properties.
2. Add request and response DTOs.
3. Add a service method with validation and a synchronized store operation.
4. Add an audit event for creation and relevant reads.
5. Add a controller route using `ApiResponse<T>`.
6. Add the record to search if it is part of the patient record.
7. Add tests for normal creation, missing references, immutability, duplicate handling, and concurrent access.
8. Document the endpoint in `Docs/API_ENDPOINTS.md`.
