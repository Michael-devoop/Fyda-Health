import { beforeEach, describe, expect, it } from 'vitest'
import { queryClient } from './query-client'
import {
  clearSession,
  getSignOutReason,
  getStaffSession,
  saveSession,
} from './session'

const session = {
  accessToken: 'access-token',
  refreshToken: 'refresh-token',
  tokenType: 'Bearer',
  expiresAt: new Date().toISOString(),
  role: 'Doctor',
  fullName: 'Dr. Selam Tesfaye',
  phoneNumber: '0911000001',
}

describe('staff session', () => {
  beforeEach(() => {
    sessionStorage.clear()
    queryClient.clear()
    clearSession('expired')
  })

  it('persists only the refresh token in session storage', () => {
    saveSession(session)

    expect(getStaffSession()).toEqual(session)
    expect(sessionStorage.getItem('fyda.staff.refresh')).toBe('refresh-token')
    expect(sessionStorage.getItem('fyda.staff.session')).toBeNull()
  })

  it('clears the session, refresh token, and cached query data on sign out', () => {
    saveSession(session)
    queryClient.setQueryData(['patient', '123'], { name: 'Sensitive record' })

    clearSession('idle')

    expect(getStaffSession()).toBeNull()
    expect(sessionStorage.getItem('fyda.staff.refresh')).toBeNull()
    expect(queryClient.getQueryData(['patient', '123'])).toBeUndefined()
    expect(getSignOutReason()).toBe('idle')
  })
})
