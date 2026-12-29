import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  createClinicalEntry,
  DoctorVisitApiError,
  downloadAttachment,
  getVisitDetail,
  uploadAttachment,
} from './doctor-visit-api'
import { clearSession, saveSession } from './session'

function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

function signIn() {
  saveSession({
    accessToken: 'access-token',
    refreshToken: 'refresh-token',
    tokenType: 'Bearer',
    expiresAt: '2026-01-01T12:00:00.000Z',
    role: 'Doctor',
  })
}

describe('doctor visit API', () => {
  beforeEach(() => {
    sessionStorage.clear()
    clearSession()
  })

  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('unwraps visit detail and sends the access token', async () => {
    signIn()
    const detail = { visit: { visitId: 'visit-1', patientId: 'patient-1' } }
    const fetchMock = vi
      .fn()
      .mockResolvedValue(jsonResponse({ success: true, data: detail }))
    vi.stubGlobal('fetch', fetchMock)

    await expect(getVisitDetail('visit-1')).resolves.toEqual(detail)

    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(url).toBe('/api/v1/visits/visit-1')
    expect(init.headers).toMatchObject({
      Authorization: 'Bearer access-token',
    })
  })

  it('surfaces 403 detail as a DoctorVisitApiError', async () => {
    signIn()
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        new Response(
          JSON.stringify({
            status: 403,
            detail: 'Valid patient consent for this facility is required.',
          }),
          { status: 403, headers: { 'Content-Type': 'application/problem+json' } },
        ),
      ),
    )

    await expect(
      createClinicalEntry('visit-1', { content: 'Progress note' }),
    ).rejects.toMatchObject({
      name: 'DoctorVisitApiError',
      status: 403,
      message: 'Valid patient consent for this facility is required.',
    })
  })

  it('uploads multipart data without overriding the content type', async () => {
    signIn()
    const fetchMock = vi.fn().mockResolvedValue(
      jsonResponse(
        {
          success: true,
          data: { attachmentId: 'attachment-1', fileName: 'scan.pdf' },
        },
        201,
      ),
    )
    vi.stubGlobal('fetch', fetchMock)
    const file = new File(['result'], 'scan.pdf', { type: 'application/pdf' })

    await expect(uploadAttachment('visit-1', file)).resolves.toMatchObject({
      attachmentId: 'attachment-1',
    })

    const [, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(init.body).toBeInstanceOf(FormData)
    expect(init.headers).not.toHaveProperty('Content-Type')
    expect(init.headers).toMatchObject({ Authorization: 'Bearer access-token' })
  })

  it('downloads attachment bytes through the authenticated API', async () => {
    signIn()
    const fetchMock = vi
      .fn()
      .mockResolvedValue(new Response('scan-bytes', { status: 200 }))
    vi.stubGlobal('fetch', fetchMock)

    const blob = await downloadAttachment('attachment-1')

    expect(await blob.text()).toBe('scan-bytes')
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(url).toBe('/api/v1/attachments/attachment-1')
    expect(init.headers).toMatchObject({
      Authorization: 'Bearer access-token',
    })
  })

  it('refreshes once after a 401 and retries the request', async () => {
    signIn()
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(
        jsonResponse({
          accessToken: 'new-access-token',
          refreshToken: 'new-refresh-token',
          tokenType: 'Bearer',
          expiresAt: '2026-01-01T13:00:00.000Z',
          role: 'Doctor',
        }),
      )
      .mockResolvedValueOnce(
        jsonResponse({
          success: true,
          data: { visit: { visitId: 'visit-1' } },
        }),
      )
    vi.stubGlobal('fetch', fetchMock)

    await expect(getVisitDetail('visit-1')).resolves.toEqual({
      visit: { visitId: 'visit-1' },
    })

    expect(fetchMock).toHaveBeenCalledTimes(3)
    const [url, init] = fetchMock.mock.calls[2] as [string, RequestInit]
    expect(url).toBe('/api/v1/visits/visit-1')
    expect(init.headers).toMatchObject({
      Authorization: 'Bearer new-access-token',
    })
  })

  it('fails closed when no staff session exists', async () => {
    await expect(getVisitDetail('visit-1')).rejects.toBeInstanceOf(
      DoctorVisitApiError,
    )
  })
})
