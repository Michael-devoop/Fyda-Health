import { configureApiClient } from '@fyda/api-client'
import { useSyncExternalStore } from 'react'
import {
  AuthRequestError,
  logoutStaffSession,
  refreshTokens,
} from './api'
import {
  isSessionExpired,
  ROLES,
  type FacilityType,
  type Role,
} from './roles'
import { decodeAccessToken } from './token'

export interface AuthTokenResponse {
  accessToken: string | null
  tokenType?: string | null
  expiresAt: string
  role?: string | null
  roles?: string[] | null
  facilityId?: string | null
  facilityName?: string | null
  facilityType?: string | null
  fullName?: string | null
  phoneNumber?: string | null
  refreshToken?: string | null
  refreshTokenExpiresAt?: string | null
}

export interface AuthSession {
  accessToken: string
  refreshToken?: string | null
  tokenType: string
  expiresAt: string
  role: Role | null
  roles: Role[]
  facilityType: FacilityType | null
  facilityId?: string | null
  facilityName?: string
  fullName?: string
  phoneNumber?: string
}

export interface AuthSessionInput extends AuthTokenResponse {
  accessToken: string | null
}

export type SignOutReason =
  | 'required'
  | 'expired'
  | 'idle'
  | 'manual'
  | 'locked'
export type AuthClearedListener = (reason: SignOutReason) => void

export const REFRESH_LOCK_NAME = 'fydahealth.auth.refresh'

// Only the refresh token is stored, and only for this tab. The access token stays in memory.
const REFRESH_TOKEN_KEY = 'fyda.staff.refresh'
const LAST_ACTIVE_KEY = 'fyda.staff.active'
/** A stored session is not restored after this long without activity. */
export const RESTORE_IDLE_LIMIT_MS = 15 * 60_000
const RENEW_BEFORE_EXPIRY_MS = 60_000

interface LockManagerLike {
  request<T>(
    name: string,
    options: { mode: 'exclusive' },
    callback: () => Promise<T>,
  ): Promise<T>
}

let session: AuthSession | null = null
let refreshPromise: Promise<AuthSession> | null = null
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

function withRefreshLock<T>(task: () => Promise<T>): Promise<T> {
  const locks =
    typeof navigator === 'undefined'
      ? undefined
      : (navigator as Navigator & { locks?: LockManagerLike }).locks
  if (!locks?.request) return task()
  return locks.request(REFRESH_LOCK_NAME, { mode: 'exclusive' }, task)
}

export function normalizeAuthSession(next: AuthSessionInput): AuthSession {
  const accessToken = next.accessToken ?? ''
  const claims = decodeAccessToken(accessToken)

  return {
    accessToken,
    refreshToken: next.refreshToken ?? undefined,
    tokenType: next.tokenType ?? 'Bearer',
    expiresAt: claims.expiresAt ?? next.expiresAt,
    role: claims.role,
    roles: claims.roles,
    facilityType: claims.facilityType,
    facilityId: claims.facilityId ?? next.facilityId ?? null,
    facilityName: claims.facilityName ?? next.facilityName ?? undefined,
    fullName: next.fullName ?? claims.fullName ?? undefined,
    phoneNumber: next.phoneNumber ?? undefined,
  }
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

function storage(): Storage | null {
  try {
    return typeof sessionStorage === 'undefined' ? null : sessionStorage
  } catch {
    return null
  }
}

function isPatient(value: AuthSession) {
  return value.roles.length === 1 && value.roles[0] === ROLES.Patient
}

function recordActivity() {
  if (session) storage()?.setItem(LAST_ACTIVE_KEY, String(Date.now()))
}

function recentlyActive() {
  const last = Number(storage()?.getItem(LAST_ACTIVE_KEY))
  return Date.now() - last < RESTORE_IDLE_LIMIT_MS
}

if (typeof window !== 'undefined') {
  for (const event of ['pointerdown', 'keydown', 'scroll'] as const) {
    window.addEventListener(event, recordActivity, { passive: true })
  }
}

let renewTimer: ReturnType<typeof setTimeout> | undefined

/** Renews the access token shortly before it expires, while the user is active. */
function scheduleRenewal(current: AuthSession) {
  clearTimeout(renewTimer)
  const delay = Date.parse(current.expiresAt) - Date.now() - RENEW_BEFORE_EXPIRY_MS
  // setTimeout cannot hold longer delays than a signed 32-bit number.
  if (!current.refreshToken || !(delay > 0 && delay < 2 ** 31)) return
  renewTimer = setTimeout(() => {
    if (recentlyActive()) void refreshAuthSession().catch(() => {})
  }, delay)
}

export function saveAuthSession(next: AuthSessionInput) {
  const firstSave = !session
  session = normalizeAuthSession(next)
  signOutReason = 'expired'
  if (session.refreshToken && !isPatient(session)) {
    storage()?.setItem(REFRESH_TOKEN_KEY, session.refreshToken)
    if (firstSave) recordActivity()
    scheduleRenewal(session)
  }
  emit()
  return session
}

export function clearAuthSession(reason: SignOutReason = 'expired') {
  session = null
  signOutReason = reason
  clearTimeout(renewTimer)
  storage()?.removeItem(REFRESH_TOKEN_KEY)
  storage()?.removeItem(LAST_ACTIVE_KEY)
  emit()
  for (const listener of clearedListeners) listener(reason)
}

export function refreshAuthSession(): Promise<AuthSession> {
  if (refreshPromise) return refreshPromise

  if (!session?.refreshToken) {
    return Promise.reject(
      new Error('This session cannot be refreshed. Sign in again.'),
    )
  }

  let task: Promise<AuthSession>
  task = withRefreshLock(async () => {
    const activeSession = session
    const refreshToken = activeSession?.refreshToken
    if (!activeSession || !refreshToken) {
      throw new Error('This session cannot be refreshed. Sign in again.')
    }

    try {
      const refreshed = await refreshTokens(refreshToken)
      if (session !== activeSession) {
        throw new Error('The session changed while it was being refreshed.')
      }
      return saveAuthSession({
        ...refreshed,
        facilityId: refreshed.facilityId ?? activeSession.facilityId,
        facilityName: refreshed.facilityName ?? activeSession.facilityName,
      })
    } catch (cause) {
      if (cause instanceof AuthRequestError && cause.status === 401) {
        clearAuthSession('expired')
      }
      throw cause
    }
  }).finally(() => {
    if (refreshPromise === task) refreshPromise = null
  })

  refreshPromise = task
  return refreshPromise
}

/**
 * Clears the in-memory session immediately (which also clears query caches via
 * app listeners) and best-effort revokes the staff refresh token server-side.
 * Patient sessions have no refresh/logout endpoint yet and are cleared locally.
 */
export async function signOut(reason: SignOutReason = 'manual'): Promise<void> {
  const current = session
  const refreshToken = current?.refreshToken
  const isPatientSession =
    current?.roles.length === 1 && current.roles[0] === ROLES.Patient

  clearAuthSession(reason)

  if (!refreshToken || isPatientSession) return

  try {
    await logoutStaffSession(refreshToken)
  } catch {
    // Local sign-out already happened; revocation is best-effort.
  }
}

let restorePromise: Promise<AuthSession | null> | null = null

/** After a page reload, signs back in with the stored refresh token. */
function restoreStoredSession(): Promise<AuthSession | null> {
  const refreshToken = storage()?.getItem(REFRESH_TOKEN_KEY)
  if (!refreshToken) return Promise.resolve(null)
  if (!recentlyActive()) {
    clearAuthSession('idle')
    void logoutStaffSession(refreshToken).catch(() => {})
    return Promise.resolve(null)
  }

  restorePromise ??= withRefreshLock(async () => {
    try {
      return saveAuthSession(await refreshTokens(refreshToken))
    } catch (cause) {
      if (cause instanceof AuthRequestError && cause.status === 401) {
        clearAuthSession('expired')
      }
      return null
    }
  }).finally(() => {
    restorePromise = null
  })
  return restorePromise
}

export async function restoreAuthSession(): Promise<AuthSession | null> {
  if (!session) return restoreStoredSession()
  if (isSessionExpired(session)) {
    clearAuthSession('expired')
    return null
  }
  return session
}

configureApiClient({
  getAccessToken: () => session?.accessToken ?? null,
  getTokenType: () => session?.tokenType ?? 'Bearer',
  refreshSession: refreshAuthSession,
})
