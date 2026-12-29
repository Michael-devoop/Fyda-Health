import type { AuthTokenResponse } from './session'

export const GENERIC_LOGIN_ERROR =
  'Sign-in failed. Check your details and try again.'

export interface StaffFacilityChoice {
  facilityId: string
  facilityName: string | null
  facilityType: string | null
}

export interface LoginChallenge {
  challengeId: string
  expiresAt: string
  facilities?: StaffFacilityChoice[]
  requiresFacilitySelection?: boolean
}

export interface AcceptStaffInviteInput {
  phoneNumber: string
  inviteCode: string
  newPassword: string
}

export interface ChangeTemporaryPasswordInput {
  phoneNumber: string
  temporaryPassword: string
  newPassword: string
}

export interface CompletePasswordResetInput {
  challengeId: string
  code: string
  newPassword: string
}

export class AuthRequestError extends Error {
  readonly status: number
  readonly title?: string
  readonly detail?: string

  constructor(
    message: string,
    status: number,
    options?: { title?: string; detail?: string },
  ) {
    super(message)
    this.name = 'AuthRequestError'
    this.status = status
    this.title = options?.title
    this.detail = options?.detail
  }
}

export function isPasswordChangeRequired(error: unknown): boolean {
  if (!(error instanceof AuthRequestError) || error.status !== 403) {
    return false
  }
  const text = `${error.title ?? ''} ${error.detail ?? ''} ${error.message}`
  return /password change required/i.test(text)
}

async function postJson<T>(path: string, body: unknown): Promise<T> {
  const response = await fetch(path, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
  const hasBody = response.status !== 204 && response.status !== 205
  const payload = hasBody
    ? ((await response.json().catch(() => null)) as {
        title?: string
        detail?: string
      } | null)
    : null

  if (!response.ok) {
    throw new AuthRequestError(
      payload?.detail ??
        payload?.title ??
        `The request failed with status ${response.status}.`,
      response.status,
      { title: payload?.title, detail: payload?.detail },
    )
  }

  return payload as T
}

export function loginWithPassword(phoneNumber: string, password: string) {
  return postJson<LoginChallenge>('/api/v1/auth/staff/login', {
    phoneNumber: phoneNumber.trim(),
    password,
  })
}

export function submitLoginCode(
  challengeId: string,
  code: string,
  facilityId?: string,
) {
  return postJson<AuthTokenResponse>('/api/v1/auth/staff/mfa', {
    challengeId,
    code,
    facilityId: facilityId || undefined,
  })
}

export function refreshTokens(refreshToken: string) {
  return postJson<AuthTokenResponse>('/api/v1/auth/staff/refresh', {
    refreshToken,
  })
}

export function logoutStaffSession(refreshToken: string) {
  return postJson<void>('/api/v1/auth/staff/logout', {
    refreshToken,
  })
}

export function acceptStaffInvite(input: AcceptStaffInviteInput) {
  return postJson<void>('/api/v1/auth/staff/invite/accept', {
    phoneNumber: input.phoneNumber.trim(),
    inviteCode: input.inviteCode.trim(),
    newPassword: input.newPassword,
  })
}

export function changeTemporaryPassword(input: ChangeTemporaryPasswordInput) {
  return postJson<void>('/api/v1/auth/staff/temporary-password/change', {
    phoneNumber: input.phoneNumber.trim(),
    temporaryPassword: input.temporaryPassword,
    newPassword: input.newPassword,
  })
}

export function requestPasswordReset(phoneNumber: string) {
  return postJson<LoginChallenge | null>(
    '/api/v1/auth/staff/password-reset',
    {
      phoneNumber: phoneNumber.trim(),
    },
  )
}

export function completePasswordReset(input: CompletePasswordResetInput) {
  return postJson<void>('/api/v1/auth/staff/password-reset/complete', {
    challengeId: input.challengeId,
    code: input.code,
    newPassword: input.newPassword,
  })
}

export function loginPatientWithFaydaId(faydaId: string) {
  return postJson<LoginChallenge | null>('/api/v1/auth/patient/login', {
    faydaId: faydaId.trim(),
  })
}

export function submitPatientLoginCode(challengeId: string, code: string) {
  return postJson<AuthTokenResponse>('/api/v1/auth/patient/login/verify', {
    challengeId,
    code,
  })
}
