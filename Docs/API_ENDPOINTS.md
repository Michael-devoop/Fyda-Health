# FydaHealth API Documentation

## Overview

FydaHealth is an ASP.NET Core Web API for centralized healthcare records. The current implementation uses a dependency-injection-managed in-memory store. Data is shared by all requests while the application is running and is lost when the process stops.

Base URL during local development:

```text
http://localhost:5150
```

All successful responses use the following envelope:

```json
{
  "success": true,
  "message": null,
  "data": {}
}
```

Error responses are returned as RFC 7807 problem details by the exception middleware:

```json
{
  "type": "https://httpstatuses.io/404",
  "title": "Encounter not found.",
  "status": 404,
  "traceId": "..."
}
```

## Swagger

Swagger is enabled in every hosting environment.

- Swagger UI: `GET /swagger`
- OpenAPI document: `GET /swagger/v1/swagger.json`

The Swagger document includes XML comments, API metadata, and a JWT Bearer security definition. Authentication is documented but not currently enforced because the scaffold does not yet include authentication middleware or an identity provider.

## Patient Endpoints

### Create a patient

```http
POST /api/patients
Content-Type: application/json
```

Request:

```json
{
  "faydaId": "FAYDA-00000001",
  "fullName": "Test Patient",
  "dateOfBirth": "1990-01-01",
  "sex": "Other",
  "phone": "+251911123456",
  "region": "Addis Ababa"
}
```

Returns `201 Created` with a `PatientDto`. Fayda IDs must be unique. A duplicate Fayda ID returns `409 Conflict`.

### List patients

```http
GET /api/patients
```

Returns patients sorted by full name.

### Get a patient

```http
GET /api/patients/{id}
```

Returns `404 Not Found` when the patient does not exist.

## Encounter Endpoints

The original scaffold did not contain an encounter module. The following minimal endpoint provides the required encounter integration point for notes and laboratory orders.

### Create an encounter

```http
POST /api/encounters
Content-Type: application/json
```

Request:

```json
{
  "patientId": "00000000-0000-0000-0000-000000000000",
  "doctorId": "doctor-1",
  "facilityId": "facility-1"
}
```

An encounter starts in the `Open` state.

Possible encounter states:

- `Open` — accepts clinical notes and laboratory orders.
- `AwaitingDoctor` — all laboratory work is complete or cancelled and the doctor can review it.
- `Closed` — no further laboratory orders are accepted.

## Clinical Notes

A clinical note is represented internally as a `ClinicalEntry`. Notes are append-only. There are no update or delete endpoints.

### Create a clinical note

```http
POST /api/encounters/{id}/notes
Content-Type: application/json
```

Request:

```json
{
  "type": "Progress",
  "content": "Patient reports improved symptoms.",
  "authorId": "doctor-1",
  "facilityId": "facility-1"
}
```

Returns `201 Created`.

Each note includes:

- `entryId`
- `encounterId`
- `type`
- `content`
- `authorId`
- `facilityId`
- `createdAt`
- `prevHash`
- `hash`

`prevHash` references the previous clinical-entry hash. The note hash is generated with SHA-256 from deterministic field serialization.

### Retrieve notes for an encounter

```http
GET /api/encounters/{id}/notes
```

Notes are returned in creation order. The encounter must exist.

### Retrieve an individual note

```http
GET /api/notes/{id}
```

Returns `404 Not Found` when the note does not exist.

## Addenda

An addendum corrects or supplements a clinical entry without changing the original note. Addenda are also append-only.

### Create an addendum

```http
POST /api/notes/{id}/addenda
Content-Type: application/json
```

Request:

```json
{
  "content": "The medication dosage was entered incorrectly. The correct dosage is 10 mg.",
  "authorId": "doctor-1",
  "facilityId": "facility-1"
}
```

Returns `201 Created`.

The original note remains unchanged.

### Retrieve addenda for a note

```http
GET /api/notes/{id}/addenda
```

Returns addenda in creation order and returns `404 Not Found` if the target note does not exist.

## Laboratory Endpoints

### Create a laboratory order

```http
POST /api/encounters/{encounterId}/lab-orders
Content-Type: application/json
```

Request:

```json
{
  "doctorId": "doctor-1",
  "test": "Complete Blood Count"
}
```

The doctor must match the doctor assigned to the encounter. A mismatch returns `403 Forbidden`.

An order starts with status `Ordered`.

### Retrieve the laboratory worklist

```http
GET /api/lab-orders?status=Ordered
```

The `status` query parameter is optional. Supported values are:

- `Ordered`
- `Completed`
- `Cancelled`

Without a status filter, all laboratory orders are returned in order of creation.

### Submit a laboratory result

```http
POST /api/lab-orders/{orderId}/results
Content-Type: application/json
```

Request:

```json
{
  "technicianId": "technician-1",
  "value": "Normal",
  "unit": "mg/dL",
  "refRange": "70-100",
  "reportUri": "https://reports.example.test/lab/123"
}
```

Returns `201 Created`.

A laboratory result contains the order, encounter, doctor, technician, test, result value, unit, reference range, report URI, timestamp, and SHA-256 hash.

Only one result can be submitted for an order. A second submission returns `409 Conflict`.

Submitting a result:

1. Verifies that the order exists.
2. Rejects cancelled orders.
3. Rejects duplicate results.
4. Creates an immutable result.
5. Changes the order to `Completed`.
6. Changes the encounter to `AwaitingDoctor` when every order for that encounter is completed or cancelled.

### Cancel a laboratory order

```http
POST /api/lab-orders/{orderId}/cancel?actor=doctor-1
```

Only orders in the `Ordered` state can be cancelled. A completed or already cancelled order returns `409 Conflict`.

## Audit Logs

Audit logs are append-only and cannot be changed or deleted through the API.

Each audit entry includes:

- `auditId`
- `actor`
- `action`
- `resource`
- `timestamp`
- `ip`
- `result`
- `prevHash`
- `hash`

Audit writes are protected by the shared store lock. This prevents concurrent requests from producing broken hash chains.

### List and filter audit logs

```http
GET /api/audit-logs
GET /api/audit-logs/search
```

Supported query parameters:

- `actor`
- `action`
- `resource`
- `from`
- `to`
- `result`
- `page`
- `pageSize`

Example:

```http
GET /api/audit-logs/search?actor=doctor-1&action=ClinicalEntryCreated&page=1&pageSize=25
```

Dates must be valid ISO-8601 date-time values. `from` cannot be later than `to`. Page sizes must be between 1 and 100.

### Retrieve one audit log

```http
GET /api/audit-logs/{id}
```

### Verify the audit chain

```http
GET /api/audit-logs/verify
```

Returns `true` when every audit record points to the preceding record and every stored hash matches the deterministic SHA-256 calculation.

## Patient History and Record Search

### Patient history by Fayda ID

```http
GET /api/patients/{faydaId}/history?page=1&pageSize=50
```

Returns clinical entries, addenda, and laboratory results associated with the patient's encounters. Results are sorted newest first.

An unknown Fayda ID returns `404 Not Found`.

### Search records

```http
GET /api/records/search
```

Supported filters:

- `faydaId`
- `encounterId`
- `facilityId`
- `authorId`
- `recordType`
- `from`
- `to`
- `page`
- `pageSize`

Supported record types:

- `ClinicalEntry`
- `Note`
- `Addendum`
- `LabResult`

Example:

```http
GET /api/records/search?faydaId=FAYDA-00000001&facilityId=facility-1&recordType=ClinicalEntry&page=1&pageSize=20
```

Search results contain:

```json
{
  "recordType": "ClinicalEntry",
  "recordId": "00000000-0000-0000-0000-000000000000",
  "encounterId": "00000000-0000-0000-0000-000000000000",
  "facilityId": "facility-1",
  "authorId": "doctor-1",
  "createdAt": "2026-01-01T10:00:00Z",
  "record": {}
}
```

Results are sorted by creation time descending and then record ID. Pagination is applied after sorting.

## Validation and HTTP Status Codes

| Status | Meaning |
| --- | --- |
| `200 OK` | Successful retrieval, search, verification, or cancellation. |
| `201 Created` | A patient, encounter, note, addendum, lab order, or lab result was created. |
| `400 Bad Request` | Required data is missing, IDs are invalid, dates are invalid, or pagination is invalid. |
| `403 Forbidden` | The requested doctor is not assigned to the encounter. |
| `404 Not Found` | The referenced patient, encounter, note, lab order, or audit record does not exist. |
| `409 Conflict` | Duplicate Fayda ID/result or invalid state transition. |
| `500 Internal Server Error` | An unexpected server error. Internal exception details are not returned. |

## Security and Integration Limitations

The current scaffold contains permission and role constants, but it does not contain:

- JWT authentication middleware
- A staff/user directory
- Doctor or laboratory-technician identity verification
- Facility-scope authorization handlers
- Consent records or consent validation

For this reason, the current implementation records supplied actor, author, doctor, technician, and facility identifiers but does not claim to authenticate or authorize them. These are integration points for the existing authorization layer when it is added.

Cross-facility consent enforcement is also not implemented because no consent model or service exists in the scaffold.

## Running the API

```powershell
dotnet run --project FydaHealth.Api.csproj
```

Open `http://localhost:5150/swagger`.

## Running Tests

```powershell
dotnet test Tests/FydaHealth.Api.Tests.csproj
```

The test project verifies note/addendum preservation, duplicate laboratory result prevention, encounter status transitions, search filters, and concurrent audit-chain writes.
