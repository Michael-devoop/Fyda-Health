import { setupServer } from 'msw/node'
import { afterAll, afterEach, beforeAll, describe, expect, it } from 'vitest'
import {
  DEMO_FACILITY_ADMIN,
  DEMO_PHARMACIST,
  DEMO_PHARMACY_ADMIN,
} from '../../lib/demo-accounts'
import { handlers } from './handlers'

const server = setupServer(...handlers)

beforeAll(() => server.listen())
afterEach(() => server.resetHandlers())
afterAll(() => server.close())

function post(path: string, body: unknown) {
  return fetch(`http://localhost${path}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
}

async function signIn(account: {
  phoneNumber: string
  password: string
  code: string
}) {
  const loginResponse = await post('/api/v1/auth/staff/login', {
    phoneNumber: account.phoneNumber,
    password: account.password,
  })
  expect(loginResponse.status).toBe(200)
  const challenge = (await loginResponse.json()) as { challengeId: string }

  const mfaResponse = await post('/api/v1/auth/staff/mfa', {
    challengeId: challenge.challengeId,
    code: account.code,
  })
  expect(mfaResponse.status).toBe(200)
  return (await mfaResponse.json()) as {
    refreshToken: string
    role: string
    facilityName: string
  }
}

describe('pharmacy mock API', () => {
  it('signs in a pharmacist with a password and one-time code', async () => {
    const session = await signIn(DEMO_PHARMACIST)
    expect(session.role).toBe('Pharmacist')
    expect(session.facilityName).toBe('Fyda Health Central')
    expect(session.refreshToken).toBeTruthy()
  })

  it('signs in a pharmacy admin', async () => {
    const session = await signIn(DEMO_PHARMACY_ADMIN)
    expect(session.role).toBe('PharmacyAdmin')
  })

  it('rejects a wrong verification code', async () => {
    const loginResponse = await post('/api/v1/auth/staff/login', {
      phoneNumber: DEMO_FACILITY_ADMIN.phoneNumber,
      password: DEMO_FACILITY_ADMIN.password,
    })
    const challenge = (await loginResponse.json()) as { challengeId: string }
    const mfaResponse = await post('/api/v1/auth/staff/mfa', {
      challengeId: challenge.challengeId,
      code: '000000',
    })
    expect(mfaResponse.status).toBe(400)
  })

  it('rejects invalid credentials', async () => {
    const response = await post('/api/v1/auth/staff/login', {
      phoneNumber: DEMO_PHARMACIST.phoneNumber,
      password: 'wrong-password',
    })
    expect(response.status).toBe(401)
  })

  it('refreshes a valid refresh token and rejects unknown tokens', async () => {
    const session = await signIn(DEMO_PHARMACIST)
    const refreshResponse = await post('/api/v1/auth/staff/refresh', {
      refreshToken: session.refreshToken,
    })
    expect(refreshResponse.status).toBe(200)
    const refreshed = (await refreshResponse.json()) as {
      role: string
      refreshToken: string
    }
    expect(refreshed.role).toBe('Pharmacist')
    expect(refreshed.refreshToken).not.toBe(session.refreshToken)

    const invalidResponse = await post('/api/v1/auth/staff/refresh', {
      refreshToken: 'not-a-token',
    })
    expect(invalidResponse.status).toBe(401)
  })

  it('returns the placeholder dashboard summary', async () => {
    const response = await fetch('http://localhost/api/v1/pharmacy/dashboard')
    expect(response.status).toBe(200)
    const payload = (await response.json()) as {
      success: boolean
      data: { facilityName: string }
    }
    expect(payload.success).toBe(true)
    expect(payload.data.facilityName).toBe('Fyda Health Central')
  })
})
