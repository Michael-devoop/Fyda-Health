# Staff app

Staff web app for Fyda Health. React, TanStack Router, TanStack Query, Vite,
and Tailwind CSS via `@fyda/ui`.

## Run

```bash
pnpm --filter staff dev
```

The dev server proxies other `/api` traffic to `VITE_API_PROXY`
(default `https://localhost:7277`). For the HTTP launch profile use
`VITE_API_PROXY=http://localhost:5211`.

## Sign in

The staff sign-in flow is a full-screen two-step flow: phone number and
password, then the 6-digit verification code. The backend returns the staff
role and facility with the session, so there is no authenticator setup or
facility picker step. The access token lives only in memory; the refresh token
is kept in `sessionStorage`, so a same-tab reload restores the session without
persisting the access token.

## Backend

The real API endpoints used by the app are:

- `POST /api/v1/auth/staff/login` (phone number and password)
- `POST /api/v1/auth/staff/mfa` (verification code; returns access and refresh tokens)
- `POST /api/v1/auth/staff/refresh` (rotates the refresh token)
- `POST /api/v1/consents/requests`
- `POST /api/v1/consents/requests/{requestId}/complete`
- `POST /api/v1/consents/requests/{requestId}/approve`
- `POST /api/v1/consents/requests/{requestId}/verify`
- `GET /api/v1/consents`
- `DELETE /api/v1/consents/{grantId}`

Seeded development staff use password `Passw0rd!`:

- `0911000001` — Doctor (Dr. Selam Tesfaye)
- `0911000002` — Nurse
- `0911000003` — Lab technician
- `0911000004` — Pharmacist
- `0911000005` — Facility admin

In development the API logs the generated SMS verification code to the console.
The fake Fayda integration accepts verification code `123456` and resolves to
the seeded patient Almaz Bekele (`3078213602903794`).

## Mock API

In development the app starts an MSW service worker before rendering unless
`VITE_USE_MSW=false` is set. Handlers mirror the real endpoints above and also
cover `POST /api/v1/consents/requests/{requestId}/verify`.

Demo mock account: `0911000001` / `Passw0rd!`, verification code `123456`.
Mock consent state is in memory and resets when the page reloads. Mock refresh
tokens are self-contained, so session restore works after a reload.
