import { beforeEach, describe, expect, it } from 'vitest'
import { queryClient } from './query-client'
import {
  clearSession,
  getSignOutReason,
  getStaffSession,
  saveSession,
} from './session'

function base64Url(value: string) {
  return btoa(value).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/g, '')
}

function token(payload: Record<string, unknown>) {
  return `${base64Url(JSON.stringify({ alg: 'none', typ: 'JWT' }))}.${base64Url(
    JSON.stringify(payload),
  )}.signature`
}

const futureExp = Math.floor(Date.parse('2030-01-01T00:00:00.000Z') / 1000)

const session = {
  accessToken: token({
    role: 'Doctor',
    facility_type: 'Hospital',
    facility_id: 'facility-1',
    facility_name: 'Fyda Health Central',
    exp: futureExp,
  }),
  refreshToken: 'refresh-token',
  tokenType: 'Bearer',
  expiresAt: '2030-01-01T00:00:00.000Z',
  fullName: 'Dr. Selam Tesfaye',
  phoneNumber: '0911000001',
}

describe('staff session', () => {
  beforeEach(() => {
    sessionStorage.clear()
    localStorage.clear()
    queryClient.clear()
    clearSession('expired')
  })

  it('never stores the access token and reads the role from it', () => {
    saveSession(session)

    expect(getStaffSession()).toMatchObject({
      role: 'Doctor',
      roles: ['Doctor'],
      facilityType: 'Hospital',
      fullName: 'Dr. Selam Tesfaye',
      phoneNumber: '0911000001',
    })
    expect(JSON.stringify(sessionStorage)).not.toContain(session.accessToken)
    expect(localStorage.length).toBe(0)
  })

  it('clears the session, refresh token, and cached query data on sign out', () => {
    saveSession(session)
    queryClient.setQueryData(['patient', '123'], { name: 'Sensitive record' })

    clearSession('idle')

    expect(getStaffSession()).toBeNull()
    expect(sessionStorage.length).toBe(0)
    expect(localStorage.length).toBe(0)
    expect(queryClient.getQueryData(['patient', '123'])).toBeUndefined()
    expect(getSignOutReason()).toBe('idle')
  })
})
