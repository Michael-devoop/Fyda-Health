# Backend TODO (frontend integration gaps)

These are additive backend contract items needed by the frontend. The frontend must
use empty states (Option A) until each endpoint exists; do not invent or hardcode
sample data.

1. **Facility visit-list/stats endpoint (priority)**
   - Needed for the front-desk "Today's patients" list, flow board and stats.
   - Facility-scoped read endpoint returning today's visits with patient display
     fields, stage/status, consent state, assigned doctor, wait timing and aggregate
     counts for the caller's facility.
   - The frontend currently hides these surfaces without this endpoint.

2. **Global staff verification queue endpoint**
   - Proposed additive endpoint: `GET /api/v1/staff?status=PendingVerification`.
   - Needed so the admin Approvals screen does not aggregate staff across facilities
     on the client.
   - Pending approval before frontend implementation; frontend only reads the
     facility-scoped staff routes that exist today.

3. **Patient auth refresh/logout endpoints**
   - Needed for patient sessions to refresh without re-login and to revoke server
     sessions on sign-out.
   - For now the portal re-logs in when its access token expires; patient sign-out
     clears in-memory session and query cache only.
   - Proposed: `POST /api/v1/auth/patient/refresh` and
     `POST /api/v1/auth/patient/logout` with hashed, rotating patient refresh tokens.

4. **Pharmacy FacilityAdmin dispense log (no clinical detail) — DEFERRED, not removed**
   - Non-clinical, facility-scoped dispense log for the pharmacy FacilityAdmin
     persona. Needs an additive read endpoint with no diagnosis, notes or other
     clinical detail.
   - Deferred for now; keep the route/feature out of demo-data mode until the
     endpoint exists. Pharmacy FacilityAdmin has staff management only in the
     current UI.

5. **Other identified read gaps (Option A: hide/trim until supplied)**
   - Facility-level pharmacy dashboard counts and facility prescription worklist.
   - Doctor facility-wide lab and prescription worklists.
   - Facility metadata fields missing from `FacilityDto` (region, address, contact).
   - Staff verification/suspension status distinctions and a staff reactivation
     route.
