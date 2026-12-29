import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  approveConsentRequest,
  completeFaydaConsent,
  ConsentApiError,
  createConsentRequest,
} from './consent-api'
import { clearSession, saveSession } from './session'

function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

function signIn(accessToken = 'access-token', refreshToken = 'refresh-token') {
  saveSession({
    accessToken,
    refreshToken,
    tokenType: 'Bearer',
    expiresAt: '2026-01-01T12:00:00.000Z',
    role: 'Doctor',
    facilityId: '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11',
  })
}

describe('consent API', () => {
  beforeEach(() => {
    sessionStorage.clear()
    clearSession()
    vi.restoreAllMocks()
  })

  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('creates a consent request with the staff access token', async () => {
    signIn()
    const fetchMock = vi
      .fn()
      .mockResolvedValue(
        jsonResponse({
          requestId: 'request-1',
          status: 'Pending',
          faydaLoginUrl: 'http://localhost/consent/fayda/callback',
        }),
      )
    vi.stubGlobal('fetch', fetchMock)

    await createConsentRequest({
      scope: 'FullHistory',
      purpose: 'Continuity of care',
      standing: false,
    })

    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/consents/requests',
      expect.objectContaining({
        method: 'POST',
        headers: expect.objectContaining({
          Authorization: 'Bearer access-token',
          'Content-Type': 'application/json',
        }),
      }),
    )
  })

  it('completes Fayda consent without staff authentication', async () => {
    const fetchMock = vi.fn().mockResolvedValue(
      jsonResponse({
        approvalToken: 'approval-token',
        patientName: 'Almaz Bekele',
        facilityId: '6a1f7c1e-5b3a-4f9e-9c25-0f0a5d8b1a11',
        scope: 'FullHistory',
        purpose: 'Continuity of care',
        expiresAt: '2026-01-01T10:05:00.000Z',
      }),
    )
    vi.stubGlobal('fetch', fetchMock)

    await completeFaydaConsent('request-1', 'state-1', '123456')

    const [, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(init.headers).not.toHaveProperty('Authorization')
    expect(JSON.parse(String(init.body))).toEqual({
      state: 'state-1',
      code: '123456',
    })
  })

  it('shares the patient decision with the approval token', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValue(jsonResponse({ status: 'Active' }))
    vi.stubGlobal('fetch', fetchMock)

    await approveConsentRequest('request-1', 'approval-token', true)

    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/consents/requests/request-1/approve',
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({
          approvalToken: 'approval-token',
          approved: true,
        }),
      }),
    )
  })

  it('throws a ConsentApiError with the problem detail', async () => {
    signIn()
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        jsonResponse({ detail: 'Patient already has active consent.' }, 403),
      ),
    )

    await expect(
      createConsentRequest({
        scope: 'FullHistory',
        purpose: 'Continuity of care',
        standing: false,
      }),
    ).rejects.toMatchObject({
      name: 'ConsentApiError',
      status: 403,
      message: 'Patient already has active consent.',
    })
  })

  it('refreshes an expired access token and retries once', async () => {
    signIn('expired-token', 'refresh-token')
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(
        jsonResponse({
          accessToken: 'new-token',
          refreshToken: 'new-refresh',
          tokenType: 'Bearer',
          expiresAt: '2026-01-01T13:00:00.000Z',
          role: 'Doctor',
        }),
      )
      .mockResolvedValueOnce(jsonResponse({ status: 'Active' }))
    vi.stubGlobal('fetch', fetchMock)

    await createConsentRequest({
      scope: 'FullHistory',
      purpose: 'Continuity of care',
      standing: false,
    })

    expect(fetchMock).toHaveBeenCalledTimes(3)
    expect(fetchMock.mock.calls[1]?.[0]).toBe('/api/v1/auth/staff/refresh')
    expect(fetchMock.mock.calls[2]?.[1]).toEqual(
      expect.objectContaining({
        headers: expect.objectContaining({
          Authorization: 'Bearer new-token',
        }),
      }),
    )
  })

  it('reports a missing staff session', async () => {
    await expect(
      createConsentRequest({
        scope: 'FullHistory',
        purpose: 'Continuity of care',
        standing: false,
      }),
    ).rejects.toBeInstanceOf(ConsentApiError)
  })
})
