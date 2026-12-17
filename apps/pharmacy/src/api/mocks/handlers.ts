import { HttpResponse, http } from 'msw'
import {
  DEMO_FACILITIES,
  type DemoPharmacyAccount,
  findDemoAccount,
} from '../../lib/demo-accounts'

interface Challenge {
  phoneNumber: string
  expiresAt: number
  attempts: number
}

interface SessionResponse {
  accessToken: string
  refreshToken: string
  tokenType: string
  expiresAt: string
  role: string
  facilityId: string
  facilityName: string
  fullName: string
  phoneNumber: string
}

interface RefreshRecord {
  phoneNumber: string
  expiresAt: number
}

const challenges = new Map<string, Challenge>()
const refreshTokens = new Map<string, RefreshRecord>()

function problem(status: number, title: string, detail?: string) {
  return HttpResponse.json({ title, status, detail }, { status })
}

function isoAfter(minutes: number) {
  return new Date(Date.now() + minutes * 60_000).toISOString()
}

function issueSession(account: DemoPharmacyAccount): SessionResponse {
  const facility = DEMO_FACILITIES[0]
  const refreshToken = `mock-refresh-${crypto.randomUUID()}`
  refreshTokens.set(refreshToken, {
    phoneNumber: account.phoneNumber,
    expiresAt: Date.now() + 7 * 24 * 60 * 60_000,
  })

  return {
    accessToken: `mock-access-${crypto.randomUUID()}`,
    refreshToken,
    tokenType: 'Bearer',
    expiresAt: isoAfter(60),
    role: account.role,
    facilityId: facility.id,
    facilityName: facility.name,
    fullName: account.fullName,
    phoneNumber: account.phoneNumber,
  }
}

export const handlers = [
  http.post('*/api/v1/auth/staff/login', async ({ request }) => {
    const body = (await request.json()) as {
      phoneNumber?: string
      password?: string
    }
    const account = body.phoneNumber
      ? findDemoAccount(body.phoneNumber)
      : undefined
    if (!account || body.password !== account.password) {
      return problem(401, 'Phone number or password is incorrect.')
    }

    const challengeId = crypto.randomUUID()
    const expiresAt = isoAfter(5)
    challenges.set(challengeId, {
      phoneNumber: account.phoneNumber,
      expiresAt: Date.parse(expiresAt),
      attempts: 0,
    })
    return HttpResponse.json({ challengeId, expiresAt })
  }),

  http.post('*/api/v1/auth/staff/mfa', async ({ request }) => {
    const body = (await request.json()) as {
      challengeId?: string
      code?: string
    }
    const challenge = body.challengeId
      ? challenges.get(body.challengeId)
      : undefined

    if (!body.challengeId || !challenge) {
      return problem(400, 'The verification code is invalid.')
    }
    if (challenge.expiresAt <= Date.now()) {
      challenges.delete(body.challengeId)
      return problem(400, 'The verification code has expired.')
    }

    const account = findDemoAccount(challenge.phoneNumber)
    if (!account) {
      challenges.delete(body.challengeId)
      return problem(400, 'The verification code is invalid.')
    }
    if (body.code !== account.code) {
      challenge.attempts += 1
      if (challenge.attempts >= 3) {
        challenges.delete(body.challengeId)
        return problem(
          429,
          'Too many verification attempts.',
          'Request a new code and try again later.',
        )
      }
      return problem(400, 'The verification code is invalid.')
    }

    challenges.delete(body.challengeId)
    return HttpResponse.json(issueSession(account))
  }),

  http.post('*/api/v1/auth/staff/refresh', async ({ request }) => {
    const body = (await request.json()) as { refreshToken?: string }
    const record = body.refreshToken
      ? refreshTokens.get(body.refreshToken)
      : undefined
    if (!record || record.expiresAt <= Date.now()) {
      return problem(401, 'The refresh token is invalid or expired.')
    }

    refreshTokens.delete(body.refreshToken as string)
    const account = findDemoAccount(record.phoneNumber)
    if (!account) {
      return problem(401, 'The refresh token is invalid or expired.')
    }
    return HttpResponse.json(issueSession(account))
  }),

  http.get('*/api/v1/pharmacy/dashboard', () =>
    HttpResponse.json({
      success: true,
      data: {
        facilityName: DEMO_FACILITIES[0].name,
        pendingPrescriptions: 0,
        readyToDispense: 0,
        lowStockItems: 0,
      },
    }),
  ),
]
