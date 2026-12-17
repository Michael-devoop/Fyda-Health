import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  clearAuthSession,
  getAuthSession,
  getSignOutReason,
  onAuthSessionCleared,
  refreshAuthSession,
  restoreAuthSession,
  saveAuthSession,
  type AuthSession,
} from './session'

const session: AuthSession = {
  accessToken: 'access-token',
  refreshToken: 'refresh-token',
  tokenType: 'Bearer',
  expiresAt: '2030-01-01T00:00:00.000Z',
  role: 'Pharmacist',
  facilityId: 'facility-1',
  facilityName: 'Fyda Health Central',
  fullName: 'Pharmacist Meron Bekele',
  phoneNumber: '0911000004',
}

function jsonResponse(body: unknown, status = 200) {
  return {
    ok: status >= 200 && status < 300,
    status,
    json: async () => body,
  } as Response
}

describe('auth session', () => {
  beforeEach(() => {
    sessionStorage.clear()
    localStorage.clear()
    clearAuthSession('expired')
  })

  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('keeps the access token and role in memory and only the refresh token in session storage', () => {
    saveAuthSession(session)

    expect(getAuthSession()).toEqual(session)
    expect(getAuthSession()?.role).toBe('Pharmacist')
    expect(sessionStorage.getItem('fyda.auth.refresh')).toBe('refresh-token')
    expect(localStorage.getItem('fyda.auth.refresh')).toBeNull()
    expect(localStorage.getItem('fyda.auth.session')).toBeNull()
  })

  it('notifies listeners and clears the refresh token on sign out', () => {
    const listener = vi.fn()
    const unsubscribe = onAuthSessionCleared(listener)
    saveAuthSession(session)

    clearAuthSession('manual')

    expect(getAuthSession()).toBeNull()
    expect(getSignOutReason()).toBe('manual')
    expect(sessionStorage.getItem('fyda.auth.refresh')).toBeNull()
    expect(listener).toHaveBeenCalledWith('manual')
    unsubscribe()
  })

  it('restores the session from the refresh token', async () => {
    sessionStorage.setItem('fyda.auth.refresh', 'refresh-token')
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse(session))
    vi.stubGlobal('fetch', fetchMock)

    const restored = await restoreAuthSession()

    expect(restored).toEqual(session)
    expect(getAuthSession()).toEqual(session)
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/auth/staff/refresh',
      expect.objectContaining({ method: 'POST' }),
    )
  })

  it('clears the session when the refresh token is rejected', async () => {
    sessionStorage.setItem('fyda.auth.refresh', 'expired-token')
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        jsonResponse(
          { detail: 'The refresh token is invalid or expired.' },
          401,
        ),
      ),
    )

    await expect(refreshAuthSession()).rejects.toThrow(
      'The refresh token is invalid or expired.',
    )
    expect(getAuthSession()).toBeNull()
    expect(sessionStorage.getItem('fyda.auth.refresh')).toBeNull()
    expect(getSignOutReason()).toBe('expired')
  })
})
