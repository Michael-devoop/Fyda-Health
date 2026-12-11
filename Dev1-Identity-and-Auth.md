# Dev 1: Identity, consent and login (team lead)

**Branch:** `feature/identity-consent`

## Your folders
- `Modules/IdentityConsent`
- `Shared/Authorization`

## Build in this order
1. Project setup, Swagger and CI
2. `IConsentChecker` and a development-only fake (add purpose to the check)
3. Agree the token contents with the team: user ID, role, `facility_id`
4. Fake Fayda client, then the Fayda sandbox

## Requirements
Finish the **Must** items first.

### Must
- [ ] **FR-101** Identify patients by Fayda ID (FAN), shared by the patient or typed by staff
- [ ] **FR-102** Require a single-use OTP for every cross-facility access request
- [ ] **FR-103** Give consent that is time-limited (default 15 minutes) and limited by facility and purpose
- [ ] **FR-104** Patient can see active consents and cancel any immediately
- [ ] **FR-105** Log every access event: request, OTP sent, OTP result, consent, view, cancel
- [ ] **FR-107** Emergency read access with a reason, extra audit and patient notification
- [ ] **FR-108** OTP expires (about 5 minutes), works once, limited attempts and rate limits
- [ ] **FR-109** Verify phone ownership at enrolment and when the number changes
- [ ] **FR-903** Two-step verification for all staff accounts
- [ ] **FR-905** Cancelled consent stops all access immediately

### Should
- [ ] **FR-106** Optional standing consent for a chosen facility, with an expiry
- [ ] **FR-110** Send the patient a consent receipt
- [ ] **FR-906** Staff can reset their own password securely

## Suggested REST endpoints
A starting point; adjust as the design develops.

```
POST /api/v1/auth/staff/login
POST /api/v1/auth/staff/mfa
POST /api/v1/auth/staff/password-reset
POST /api/v1/consents/requests
POST /api/v1/consents/requests/{id}/verify
GET /api/v1/consents
DELETE /api/v1/consents/{id}
POST /api/v1/consents/emergency
```

## You need
- Audit recording from Dev 5
- Staff and facility status from Dev 2

## Others need from you
- Login tokens, role checks and the consent check for everyone

## Rules for everyone
- Work on your own branch and merge into `main` through a pull request.
- Merge small finished pieces at least weekly. Never merge a failed check.
- Never commit passwords, keys or real patient data.
- Check role, facility and patient consent before returning patient data.
- Never edit or delete committed clinical records.
- Add tests for refused cases, not only successful ones.
- Tell the team before changing anything in `Shared`.
