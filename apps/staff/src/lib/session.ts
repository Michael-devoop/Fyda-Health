import { useSyncExternalStore } from 'react'
import { queryClient } from './query-client'

export interface StaffSession {
  accessToken: string
  refreshToken?: string
  tokenType: string
  expiresAt: string
  role: string
  facilityId?: string | null
  facilityName?: string
  fullName?: string
  phoneNumber?: string
}

export type SignOutReason = 'required' | 'expired' | 'idle' | 'manual'

const REFRESH_STORAGE_KEY = 'fyda.staff.refresh'

let session: StaffSession | null = null
let restorePromise: Promise<StaffSession | null> | null = null
let signOutReason: SignOutReason = 'expired'
const listeners = new Set<() => void>()

function emit() {
  for (const listener of listeners) listener()
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

function getSnapshot() {
  return session
}

export function useStaffSession() {
  return useSyncExternalStore(subscribe, getSnapshot, () => null)
}

export function getStaffSession() {
  return session
}

export function getSignOutReason() {
  return signOutReason
}

export function saveSession(next: StaffSession) {
  session = next
  signOutReason = 'expired'
  if (next.refreshToken) {
    sessionStorage.setItem(REFRESH_STORAGE_KEY, next.refreshToken)
  }
  emit()
}

export function clearSession(reason: SignOutReason = 'expired') {
  session = null
  signOutReason = reason
  sessionStorage.removeItem(REFRESH_STORAGE_KEY)
  queryClient.clear()
  emit()
}

async function requestRefresh(refreshToken: string): Promise<StaffSession> {
  const response = await fetch('/api/v1/auth/staff/refresh', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ refreshToken }),
  })

  if (!response.ok) {
    if (response.status === 401) clearSession('expired')
    throw new Error('The session expired. Sign in again.')
  }

  return (await response.json()) as StaffSession
}

export async function refreshStaffSession(): Promise<StaffSession> {
  const refreshToken = sessionStorage.getItem(REFRESH_STORAGE_KEY)
  if (!refreshToken) {
    throw new Error('This session cannot be refreshed. Sign in again.')
  }

  const next = await requestRefresh(refreshToken)
  saveSession(next)
  return next
}

export async function restoreStaffSession(): Promise<StaffSession | null> {
  if (session) return session
  if (restorePromise) return restorePromise
  if (!sessionStorage.getItem(REFRESH_STORAGE_KEY)) return null

  restorePromise = refreshStaffSession()
    .catch(() => null)
    .finally(() => {
      restorePromise = null
    })

  return restorePromise
}
