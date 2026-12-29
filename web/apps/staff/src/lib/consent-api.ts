import type { components } from '@fyda/api-client'
import {
  getStaffSession,
  refreshStaffSession,
  type StaffSession,
} from './session'

type CreateConsentRequest =
  components['schemas']['CreateConsentRequestDTO']
type CreateConsentRequestResponse =
  components['schemas']['CreateConsentRequestResponseDTO']
type ConsentApprovalPrompt =
  components['schemas']['ConsentApprovalPromptDTO']
type ConsentApprovalResponse =
  components['schemas']['ConsentApprovalResponseDTO']

export class ConsentApiError extends Error {
  status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'ConsentApiError'
    this.status = status
  }
}

interface RequestOptions {
  method?: 'GET' | 'POST' | 'DELETE'
  body?: unknown
  auth?: boolean
  session?: StaffSession | null
  retry?: boolean
}

async function problemMessage(response: Response) {
  const payload = (await response.json().catch(() => null)) as {
    title?: string
    detail?: string
  } | null

  return (
    payload?.detail ??
    payload?.title ??
    `The request failed with status ${response.status}.`
  )
}

async function requestJson<T>(
  path: string,
  {
    method = 'GET',
    body,
    auth = true,
    session = null,
    retry = true,
  }: RequestOptions = {},
): Promise<T> {
  const staffSession = auth ? (session ?? getStaffSession()) : null
  if (auth && !staffSession) {
    throw new ConsentApiError('Sign in to continue.', 401)
  }

  const response = await fetch(path, {
    method,
    headers: {
      ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
      ...(staffSession
        ? { Authorization: `Bearer ${staffSession.accessToken}` }
        : {}),
    },
    ...(body === undefined ? {} : { body: JSON.stringify(body) }),
  })

  if (response.status === 401 && auth && retry) {
    try {
      const next = await refreshStaffSession()
      return requestJson<T>(path, {
        method,
        body,
        auth,
        session: next,
        retry: false,
      })
    } catch {
      throw new ConsentApiError('Your session expired. Sign in again.', 401)
    }
  }

  if (!response.ok) {
    throw new ConsentApiError(
      await problemMessage(response),
      response.status,
    )
  }

  return (await response.json()) as T
}

export function createConsentRequest(body: CreateConsentRequest) {
  return requestJson<CreateConsentRequestResponse>(
    '/api/v1/consents/requests',
    { method: 'POST', body },
  )
}

export function completeFaydaConsent(
  requestId: string,
  state: string,
  code: string,
) {
  return requestJson<ConsentApprovalPrompt>(
    `/api/v1/consents/requests/${requestId}/complete`,
    {
      method: 'POST',
      body: { state, code },
      auth: false,
    },
  )
}

export function approveConsentRequest(
  requestId: string,
  approvalToken: string,
  approved: boolean,
) {
  return requestJson<ConsentApprovalResponse>(
    `/api/v1/consents/requests/${requestId}/approve`,
    {
      method: 'POST',
      body: { approvalToken, approved },
      auth: false,
    },
  )
}
