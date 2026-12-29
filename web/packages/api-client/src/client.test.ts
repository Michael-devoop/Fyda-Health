import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  ApiError,
  apiFetch,
  apiRequest,
  apiRequestEnvelope,
  configureApiClient,
  resetApiClientConfiguration,
} from './client'

function jsonResponse(body: unknown, status = 200) {
  return {
    ok: status >= 200 && status < 300,
    status,
    json: async () => body,
  } as Response
}

const fetchMock = vi.fn()

beforeEach(() => {
  resetApiClientConfiguration()
  fetchMock.mockReset()
  vi.stubGlobal('fetch', fetchMock)
})

afterEach(() => {
  resetApiClientConfiguration()
  vi.unstubAllGlobals()
})

describe('authenticated api client', () => {
  it('injects the in-memory access token and retries once after a 401 refresh', async () => {
    let token: string | null = 'old-token'
    const refreshSession = vi.fn(async () => {
      token = 'new-token'
      return null
    })
    configureApiClient({
      getAccessToken: () => token,
      getTokenType: () => 'Bearer',
      refreshSession,
    })
    fetchMock
      .mockResolvedValueOnce(jsonResponse({ title: 'Unauthorized' }, 401))
      .mockResolvedValueOnce(jsonResponse({ ok: true }))

    const response = await apiFetch('/api/v1/example', { method: 'GET' })

    expect(response.status).toBe(200)
    expect(refreshSession).toHaveBeenCalledTimes(1)
    expect(fetchMock).toHaveBeenCalledTimes(2)
    const firstHeaders = new Headers(
      (fetchMock.mock.calls[0]?.[1] as RequestInit | undefined)?.headers,
    )
    const secondHeaders = new Headers(
      (fetchMock.mock.calls[1]?.[1] as RequestInit | undefined)?.headers,
    )
    expect(firstHeaders.get('Authorization')).toBe('Bearer old-token')
    expect(secondHeaders.get('Authorization')).toBe('Bearer new-token')
  })

  it('does not refresh when no token is present', async () => {
    const refreshSession = vi.fn()
    configureApiClient({ refreshSession })
    fetchMock.mockResolvedValueOnce(jsonResponse({}, 401))

    const response = await apiFetch('/api/v1/example')

    expect(response.status).toBe(401)
    expect(refreshSession).not.toHaveBeenCalled()
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('returns the original 401 response if refresh fails', async () => {
    const refreshSession = vi.fn().mockRejectedValue(new Error('session gone'))
    configureApiClient({
      getAccessToken: () => 'expired-token',
      refreshSession,
    })
    fetchMock.mockResolvedValueOnce(jsonResponse({ detail: 'expired' }, 401))

    const response = await apiFetch('/api/v1/example')

    expect(response.status).toBe(401)
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('uses the configured base URL and JSON content type for bodies', async () => {
    configureApiClient({ baseUrl: 'http://localhost:5211/' })
    fetchMock.mockResolvedValueOnce(jsonResponse({ ok: true }))

    await apiFetch('/api/v1/example', {
      method: 'POST',
      body: JSON.stringify({ name: 'test' }),
    })

    expect(fetchMock.mock.calls[0]?.[0]).toBe(
      'http://localhost:5211/api/v1/example',
    )
    const headers = new Headers(
      (fetchMock.mock.calls[0]?.[1] as RequestInit | undefined)?.headers,
    )
    expect(headers.get('Content-Type')).toBe('application/json')
  })
})

describe('apiRequest', () => {
  it('returns parsed JSON for a successful response', async () => {
    fetchMock.mockResolvedValueOnce(jsonResponse({ id: 'record-1' }))

    await expect(apiRequest('/api/v1/records/1')).resolves.toEqual({
      id: 'record-1',
    })
  })

  it('throws ApiError with the RFC7807 detail and status', async () => {
    fetchMock.mockResolvedValueOnce(
      jsonResponse(
        {
          title: 'Not Found',
          detail: 'The record was not found.',
        },
        404,
      ),
    )

    const error = await apiRequest('/api/v1/records/missing').catch(
      (cause: unknown) => cause,
    )

    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({
      status: 404,
      title: 'Not Found',
      detail: 'The record was not found.',
      message: 'The record was not found.',
    })
  })

  it('returns undefined for a 204 response', async () => {
    fetchMock.mockResolvedValueOnce(jsonResponse(null, 204))

    await expect(apiRequest('/api/v1/logout', { method: 'POST' })).resolves.toBe(
      undefined,
    )
  })
})

describe('apiRequestEnvelope', () => {
  it('unwraps the data payload', async () => {
    fetchMock.mockResolvedValueOnce(
      jsonResponse({ success: true, message: null, data: { count: 2 } }),
    )

    await expect(apiRequestEnvelope('/api/v1/summary')).resolves.toEqual({
      count: 2,
    })
  })

  it('throws when the envelope reports failure or has no data', async () => {
    fetchMock.mockResolvedValueOnce(
      jsonResponse({ success: false, message: 'No access.', data: null }),
    )

    await expect(apiRequestEnvelope('/api/v1/summary')).rejects.toThrow(
      'No access.',
    )
  })
})
