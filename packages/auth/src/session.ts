import { useSyncExternalStore } from 'react'
import { AuthRequestError, refreshTokens } from './api'

export interface AuthSession {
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
export type AuthClearedListener = (reason: SignOutReason) => void

const REFRESH_STORAGE_KEY = 'fyda.auth.refresh'

let session: AuthSession | null = null
let restorePromise: Promise<AuthSession | null> | null = null
let signOutReason: SignOutReason = 'expired'
const listeners = new Set<() => void>()
const clearedListeners = new Set<AuthClearedListener>()

function emit() {
  for (const listener of listeners) listener()
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

function getSnapshot() {
  return session
}

function storage() {
  return typeof window === 'undefined' ? null : window.sessionStorage
}

export function useAuthSession() {
  return useSyncExternalStore(subscribe, getSnapshot, () => null)
}

export function getAuthSession() {
  return session
}

export function getSignOutReason() {
  return signOutReason
}

export function onAuthSessionCleared(listener: AuthClearedListener) {
  clearedListeners.add(listener)
  return () => {
    clearedListeners.delete(listener)
  }
}

export function saveAuthSession(next: AuthSession) {
  session = next
  signOutReason = 'expired'
  const store = storage()
  if (store) {
    if (next.refreshToken) {
      store.setItem(REFRESH_STORAGE_KEY, next.refreshToken)
    } else {
      store.removeItem(REFRESH_STORAGE_KEY)
    }
  }
  emit()
}

export function clearAuthSession(reason: SignOutReason = 'expired') {
  session = null
  signOutReason = reason
  storage()?.removeItem(REFRESH_STORAGE_KEY)
  emit()
  for (const listener of clearedListeners) listener(reason)
}

export async function refreshAuthSession(): Promise<AuthSession> {
  const refreshToken = storage()?.getItem(REFRESH_STORAGE_KEY)
  if (!refreshToken) {
    throw new Error('This session cannot be refreshed. Sign in again.')
  }

  try {
    const refreshed = await refreshTokens(refreshToken)
    const next: AuthSession = {
      ...refreshed,
      facilityId: refreshed.facilityId ?? session?.facilityId,
      facilityName: refreshed.facilityName ?? session?.facilityName,
    }
    saveAuthSession(next)
    return next
  } catch (cause) {
    if (cause instanceof AuthRequestError && cause.status === 401) {
      clearAuthSession('expired')
    }
    throw cause
  }
}

export async function restoreAuthSession(): Promise<AuthSession | null> {
  if (session) return session
  if (restorePromise) return restorePromise
  if (!storage()?.getItem(REFRESH_STORAGE_KEY)) return null

  restorePromise = refreshAuthSession()
    .catch(() => null)
    .finally(() => {
      restorePromise = null
    })

  return restorePromise
}
