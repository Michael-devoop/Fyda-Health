import { afterEach, describe, expect, it, vi } from 'vitest'
import {
  AuthRequestError,
  acceptStaffInvite,
  changeTemporaryPassword,
  completePasswordReset,
  isPasswordChangeRequired,
  logoutStaffSession,
  requestPasswordReset,
  submitLoginCode,
} from './api'

function jsonResponse(body: unknown, status = 200) {
  return {
    ok: status >= 200 && status < 300,
    status,
    json: async () => body,
  } as Response
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('staff auth API', () => {
  it('sends the selected facility with the MFA code', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValue(jsonResponse({ accessToken: 'token' }))
    vi.stubGlobal('fetch', fetchMock)

    await submitLoginCode('challenge-1', '123456', 'facility-2')

    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/auth/staff/mfa',
      expect.objectContaining({ method: 'POST' }),
    )
    const init = fetchMock.mock.calls[0]?.[1] as RequestInit
    expect(JSON.parse(String(init.body))).toEqual({
      challengeId: 'challenge-1',
      code: '123456',
      facilityId: 'facility-2',
    })
  })

  it('omits facilityId when only one facility is eligible', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValue(jsonResponse({ accessToken: 'token' }))
    vi.stubGlobal('fetch', fetchMock)

    await submitLoginCode('challenge-1', '123456')

    const init = fetchMock.mock.calls[0]?.[1] as RequestInit
    expect(JSON.parse(String(init.body))).toEqual({
      challengeId: 'challenge-1',
      code: '123456',
    })
  })

  it('handles invite acceptance, temporary password, reset and logout endpoints', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(jsonResponse(null, 204))
      .mockResolvedValueOnce(jsonResponse(null, 204))
      .mockResolvedValueOnce(
        jsonResponse({ challengeId: 'reset-1', expiresAt: '2030-01-01' }, 202),
      )
      .mockResolvedValueOnce(jsonResponse(null, 204))
      .mockResolvedValueOnce(jsonResponse(null, 204))
    vi.stubGlobal('fetch', fetchMock)

    await acceptStaffInvite({
      phoneNumber: ' 0911000001 ',
      inviteCode: ' INVITE ',
      newPassword: 'new-password-123',
    })
    await changeTemporaryPassword({
      phoneNumber: '0911000001',
      temporaryPassword: 'temp-password',
      newPassword: 'new-password-123',
    })
    const challenge = await requestPasswordReset('0911000001')
    await completePasswordReset({
      challengeId: 'reset-1',
      code: '123456',
      newPassword: 'new-password-123',
    })
    await logoutStaffSession('refresh-token')

    expect(challenge).toEqual({
      challengeId: 'reset-1',
      expiresAt: '2030-01-01',
    })
    expect(fetchMock.mock.calls.map(([path]) => path)).toEqual([
      '/api/v1/auth/staff/invite/accept',
      '/api/v1/auth/staff/temporary-password/change',
      '/api/v1/auth/staff/password-reset',
      '/api/v1/auth/staff/password-reset/complete',
      '/api/v1/auth/staff/logout',
    ])
    expect(
      JSON.parse(String(fetchMock.mock.calls[0]?.[1]?.body)),
    ).toEqual({
      phoneNumber: '0911000001',
      inviteCode: 'INVITE',
      newPassword: 'new-password-123',
    })
    expect(
      JSON.parse(String(fetchMock.mock.calls[4]?.[1]?.body)),
    ).toEqual({ refreshToken: 'refresh-token' })
  })

  it('treats an empty 202 reset response as a generic accepted result', async () => {
    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      status: 202,
      json: async () => {
        throw new SyntaxError('Unexpected end of JSON input')
      },
    } as unknown as Response)
    vi.stubGlobal('fetch', fetchMock)

    await expect(requestPasswordReset('0911000001')).resolves.toBeNull()
  })

  it('recognizes the temporary-password-required 403 problem', () => {
    const error = new AuthRequestError(
      'Change the temporary password before signing in.',
      403,
      {
        title: 'Password change required.',
        detail: 'Change the temporary password before signing in.',
      },
    )

    expect(isPasswordChangeRequired(error)).toBe(true)
    expect(
      isPasswordChangeRequired(new AuthRequestError('Unauthorized', 401)),
    ).toBe(false)
    expect(isPasswordChangeRequired(new Error('Password change required.'))).toBe(
      false,
    )
  })
})
