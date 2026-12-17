import type { StaffSession } from './session'

export interface StaffLoginChallenge {
  challengeId: string
  expiresAt: string
}

async function postJson<T>(path: string, body: unknown): Promise<T> {
  const response = await fetch(path, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
  const payload = (await response.json().catch(() => null)) as {
    title?: string
    detail?: string
  } | null

  if (!response.ok) {
    throw new Error(
      payload?.detail ??
        payload?.title ??
        `The request failed with status ${response.status}.`,
    )
  }

  return payload as T
}

export function startStaffLogin(phoneNumber: string, password: string) {
  return postJson<StaffLoginChallenge>('/api/v1/auth/staff/login', {
    phoneNumber: phoneNumber.trim(),
    password,
  })
}

export function verifyStaffCode(challengeId: string, code: string) {
  return postJson<StaffSession>('/api/v1/auth/staff/mfa', {
    challengeId,
    code,
  })
}
