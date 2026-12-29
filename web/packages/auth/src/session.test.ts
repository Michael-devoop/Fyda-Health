import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  REFRESH_LOCK_NAME,
  clearAuthSession,
  getAuthSession,
  getSignOutReason,
  onAuthSessionCleared,
  refreshAuthSession,
  restoreAuthSession,
  saveAuthSession,
  signOut,
  type AuthSessionInput,
} from './session'

function base64Url(value: string) {
  return btoa(value).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/g, '')
}

function makeToken(payload: Record<string, unknown>) {
  return `${base64Url(JSON.stringify({ alg: 'none', typ: 'JWT' }))}.${base64Url(
    JSON.stringify(payload),
  )}.signature`
}

const futureExp = Math.floor(Date.parse('2030-01-01T00:00:00.000Z') / 1000)

function makeSession(overrides: Partial<AuthSessionInput> = {}): AuthSessionInput {
  return {
    accessToken: makeToken({
      sub: 'user-1',
      name: 'Pharmacist Meron Bekele',
      role: 'Pharmacist',
      facility_id: 'facility-1',
      facility_name: 'Fyda Health Central',
      facility_type: 'Hospital',
      exp: futureExp,
    }),
    refreshToken: 'refresh-token',
    tokenType: 'Bearer',
    expiresAt: '2030-01-01T00:00:00.000Z',
    role: 'Pharmacist',
    facilityId: 'facility-1',
    facilityName: 'Fyda Health Central',
    facilityType: 'Hospital',
    fullName: 'Pharmacist Meron Bekele',
    phoneNumber: '0911000004',
    ...overrides,
  }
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
    vi.restoreAllMocks()
    vi.unstubAllGlobals()
  })

  it('derives role and facilityType from the access token, not the response fields', () => {
    saveAuthSession(
      makeSession({
        accessToken: makeToken({
          role: 'Doctor',
          facility_type: 'Clinic',
          facility_id: 'facility-2',
          facility_name: 'Fyda Bole',
          exp: futureExp,
        }),
        role: 'Admin',
        facilityType: 'Pharmacy',
        facilityId: 'facility-1',
        facilityName: 'Fyda Health Central',
      }),
    )

    const session = getAuthSession()
    expect(session?.role).toBe('Doctor')
    expect(session?.roles).toEqual(['Doctor'])
    expect(session?.facilityType).toBe('Clinic')
    expect(session?.facilityId).toBe('facility-2')
    expect(session?.facilityName).toBe('Fyda Bole')
    expect(session?.expiresAt).toBe('2030-01-01T00:00:00.000Z')
  })

  it('supports multi-role token claims and missing facilityType', () => {
    saveAuthSession(
      makeSession({
        accessToken: makeToken({
          role: ['Doctor', 'LabTechnician'],
          exp: futureExp,
        }),
      }),
    )

    expect(getAuthSession()?.role).toBe('Doctor')
    expect(getAuthSession()?.roles).toEqual(['Doctor', 'LabTechnician'])
    expect(getAuthSession()?.facilityType).toBeNull()
  })

  it('stores only the refresh token, and only for this tab', () => {
    const next = makeSession()

    saveAuthSession(next)

    expect(sessionStorage.getItem('fyda.staff.refresh')).toBe('refresh-token')
    expect(JSON.stringify(sessionStorage)).not.toContain(next.accessToken)
    expect(localStorage.length).toBe(0)
  })

  it('notifies listeners and clears memory on sign out', () => {
    const listener = vi.fn()
    const unsubscribe = onAuthSessionCleared(listener)
    saveAuthSession(makeSession())

    clearAuthSession('manual')

    expect(getAuthSession()).toBeNull()
    expect(getSignOutReason()).toBe('manual')
    expect(sessionStorage.length).toBe(0)
    expect(localStorage.length).toBe(0)
    expect(listener).toHaveBeenCalledWith('manual')
    unsubscribe()
  })

  it('refreshes using the current refresh token', async () => {
    saveAuthSession(makeSession())
    const refreshed = makeSession({
      accessToken: makeToken({
        role: 'Doctor',
        facility_type: 'Hospital',
        exp: futureExp,
      }),
      refreshToken: 'refresh-token-2',
      role: 'Doctor',
      facilityType: 'Hospital',
    })
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse(refreshed))
    vi.stubGlobal('fetch', fetchMock)

    const next = await refreshAuthSession()

    expect(next.role).toBe('Doctor')
    expect(next.refreshToken).toBe('refresh-token-2')
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/auth/staff/refresh',
      expect.objectContaining({ method: 'POST' }),
    )
    expect(sessionStorage.getItem('fyda.staff.refresh')).toBe('refresh-token-2')
  })

  it('clears the session when the refresh token is rejected', async () => {
    saveAuthSession(makeSession({ refreshToken: 'expired-token' }))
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
    expect(getSignOutReason()).toBe('expired')
    expect(sessionStorage.length).toBe(0)
  })

  it('single-flights concurrent refresh calls', async () => {
    saveAuthSession(makeSession())
    let resolveResponse!: (value: Response) => void
    const pending = new Promise<Response>((resolve) => {
      resolveResponse = resolve
    })
    const fetchMock = vi.fn().mockReturnValue(pending)
    vi.stubGlobal('fetch', fetchMock)

    const first = refreshAuthSession()
    const second = refreshAuthSession()

    expect(second).toBe(first)
    expect(fetchMock).toHaveBeenCalledTimes(1)

    resolveResponse(
      jsonResponse(
        makeSession({
          refreshToken: 'refresh-token-2',
          expiresAt: '2030-01-01T00:00:00.000Z',
        }),
      ),
    )
    const renewed = await first

    expect(renewed.refreshToken).toBe('refresh-token-2')
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('serializes refresh through the cross-tab exclusive lock', async () => {
    saveAuthSession(makeSession())
    const request = vi.fn(
      (
        _name: string,
        _options: { mode: 'exclusive' },
        callback: () => Promise<unknown>,
      ) => callback(),
    )
    vi.stubGlobal('navigator', { locks: { request } })
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        jsonResponse(makeSession({ refreshToken: 'refresh-token-2' })),
      ),
    )

    await refreshAuthSession()

    expect(request).toHaveBeenCalledTimes(1)
    expect(request).toHaveBeenCalledWith(
      REFRESH_LOCK_NAME,
      { mode: 'exclusive' },
      expect.any(Function),
    )
  })

  it('keeps the old refresh token after a lost response so a retry can use the grace window', async () => {
    saveAuthSession(makeSession({ refreshToken: 'old-refresh-token' }))
    const refreshed = makeSession({ refreshToken: 'rotated-refresh-token' })
    const fetchMock = vi
      .fn()
      .mockRejectedValueOnce(new TypeError('network lost'))
      .mockResolvedValueOnce(jsonResponse(refreshed))
    vi.stubGlobal('fetch', fetchMock)

    await expect(refreshAuthSession()).rejects.toThrow('network lost')
    expect(getAuthSession()?.refreshToken).toBe('old-refresh-token')
    expect(getAuthSession()).not.toBeNull()

    const next = await refreshAuthSession()

    expect(next.refreshToken).toBe('rotated-refresh-token')
    expect(fetchMock).toHaveBeenCalledTimes(2)
    for (const call of fetchMock.mock.calls) {
      const init = call[1] as RequestInit
      expect(JSON.parse(String(init.body))).toEqual({
        refreshToken: 'old-refresh-token',
      })
    }
  })

  it('does not resurrect a session when sign-out happens during refresh', async () => {
    saveAuthSession(makeSession())
    let resolveResponse!: (value: Response) => void
    const pending = new Promise<Response>((resolve) => {
      resolveResponse = resolve
    })
    vi.stubGlobal('fetch', vi.fn().mockReturnValue(pending))

    const refreshing = refreshAuthSession()
    clearAuthSession('manual')
    resolveResponse(
      jsonResponse(makeSession({ refreshToken: 'late-refresh-token' })),
    )

    await expect(refreshing).rejects.toThrow(
      'The session changed while it was being refreshed.',
    )
    expect(getAuthSession()).toBeNull()
    expect(getSignOutReason()).toBe('manual')
  })

  it('revokes the staff refresh token and clears memory immediately on sign-out', async () => {
    const listener = vi.fn()
    const unsubscribe = onAuthSessionCleared(listener)
    saveAuthSession(makeSession())
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse(null, 204))
    vi.stubGlobal('fetch', fetchMock)

    const signingOut = signOut('manual')

    expect(getAuthSession()).toBeNull()
    expect(getSignOutReason()).toBe('manual')
    expect(listener).toHaveBeenCalledWith('manual')
    await signingOut
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/auth/staff/logout',
      expect.objectContaining({ method: 'POST' }),
    )
    const init = fetchMock.mock.calls[0]?.[1] as RequestInit
    expect(JSON.parse(String(init.body))).toEqual({
      refreshToken: 'refresh-token',
    })
    expect(sessionStorage.length).toBe(0)
    expect(localStorage.length).toBe(0)
    unsubscribe()
  })

  it('clears local state even if server sign-out revocation fails', async () => {
    saveAuthSession(makeSession())
    vi.stubGlobal(
      'fetch',
      vi.fn().mockRejectedValue(new TypeError('offline')),
    )

    await expect(signOut('manual')).resolves.toBeUndefined()

    expect(getAuthSession()).toBeNull()
    expect(getSignOutReason()).toBe('manual')
  })

  it('does not call the staff logout endpoint for a patient session', async () => {
    saveAuthSession(
      makeSession({
        accessToken: makeToken({
          role: 'Patient',
          exp: futureExp,
        }),
        role: 'Patient',
        refreshToken: 'patient-refresh',
      }),
    )
    const fetchMock = vi.fn()
    vi.stubGlobal('fetch', fetchMock)

    await signOut('manual')

    expect(fetchMock).not.toHaveBeenCalled()
    expect(getAuthSession()).toBeNull()
  })

  it('does not restore after a reload because no storage exists', async () => {
    expect(await restoreAuthSession()).toBeNull()
  })

  it('treats an expired in-memory session as signed out', async () => {
    saveAuthSession(
      makeSession({
        accessToken: makeToken({
          role: 'Doctor',
          exp: Math.floor(Date.parse('2020-01-01T00:00:00.000Z') / 1000),
        }),
        expiresAt: '2020-01-01T00:00:00.000Z',
      }),
    )

    expect(await restoreAuthSession()).toBeNull()
    expect(getAuthSession()).toBeNull()
    expect(getSignOutReason()).toBe('expired')
  })
})

describe('session restore after a reload', () => {
  afterEach(() => {
    clearAuthSession()
    sessionStorage.clear()
    vi.unstubAllGlobals()
  })

  async function reload() {
    vi.resetModules()
    return import('./session')
  }

  it('signs back in with the stored refresh token', async () => {
    saveAuthSession(makeSession())
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse(makeSession())))

    const fresh = await reload()

    expect((await fresh.restoreAuthSession())?.refreshToken).toBe('refresh-token')
    fresh.clearAuthSession()
  })

  it('asks to sign in again after a long idle period', async () => {
    saveAuthSession(makeSession())
    sessionStorage.setItem('fyda.staff.active', String(Date.now() - 16 * 60_000))
    const fetchMock = vi.fn(async () => jsonResponse(null, 204))
    vi.stubGlobal('fetch', fetchMock)

    const fresh = await reload()

    expect(await fresh.restoreAuthSession()).toBeNull()
    expect(fresh.getSignOutReason()).toBe('idle')
    expect(sessionStorage.getItem('fyda.staff.refresh')).toBeNull()
  })
})
