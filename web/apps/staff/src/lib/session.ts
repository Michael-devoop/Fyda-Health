import {
  clearAuthSession,
  getAuthSession,
  getSignOutReason as getSharedSignOutReason,
  onAuthSessionCleared,
  refreshAuthSession,
  restoreAuthSession,
  saveAuthSession,
  signOut as signOutAuth,
  useAuthSession,
  type AuthSession,
  type AuthSessionInput,
  type SignOutReason as AuthSignOutReason,
} from '@fyda/auth'
import { queryClient } from './query-client'

export type StaffSession = AuthSession
export type SignOutReason = AuthSignOutReason

onAuthSessionCleared(() => {
  queryClient.clear()
})

export function useStaffSession() {
  return useAuthSession()
}

export function getStaffSession() {
  return getAuthSession()
}

export function getSignOutReason() {
  return getSharedSignOutReason()
}

export function saveSession(next: AuthSessionInput) {
  return saveAuthSession(next)
}

export function clearSession(reason: SignOutReason = 'expired') {
  clearAuthSession(reason)
  queryClient.clear()
}

export function signOutSession(reason: SignOutReason = 'manual') {
  return signOutAuth(reason)
}

export function refreshStaffSession() {
  return refreshAuthSession()
}

export function restoreStaffSession() {
  return restoreAuthSession()
}
