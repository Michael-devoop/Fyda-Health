import { clearAuthSession } from '@fyda/auth'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { StaffAuthFlow } from './staff-auth-flow'

function base64Url(value: string) {
  return btoa(value).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/g, '')
}

function makeToken(payload: Record<string, unknown>) {
  return `${base64Url(JSON.stringify({ alg: 'none', typ: 'JWT' }))}.${base64Url(
    JSON.stringify(payload),
  )}.signature`
}

const futureExp = Math.floor(Date.parse('2030-01-01T00:00:00.000Z') / 1000)

function jsonResponse(body: unknown, status = 200) {
  return {
    ok: status >= 200 && status < 300,
    status,
    json: async () => body,
  } as Response
}

function requestBody(fetchMock: ReturnType<typeof vi.fn>, index: number) {
  const call = fetchMock.mock.calls[index]
  const init = call?.[1]
  if (!init) throw new Error(`Missing fetch call at index ${index}`)
  return JSON.parse(String((init as RequestInit).body)) as unknown
}

function fill(label: string, value: string) {
  fireEvent.change(screen.getByLabelText(label), { target: { value } })
}

beforeEach(() => {
  clearAuthSession('expired')
})

afterEach(() => {
  clearAuthSession('expired')
  vi.unstubAllGlobals()
})

describe('StaffAuthFlow', () => {
  it('requires an explicit facility choice for multi-facility accounts and sends it to MFA', async () => {
    const onAuthenticated = vi.fn()
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(
        jsonResponse({
          challengeId: 'challenge-1',
          expiresAt: '2030-01-01T00:00:00Z',
          facilities: [
            {
              facilityId: 'facility-1',
              facilityName: 'Central Hospital',
              facilityType: 'Hospital',
            },
            {
              facilityId: 'facility-2',
              facilityName: 'Bole Clinic',
              facilityType: 'Clinic',
            },
          ],
          requiresFacilitySelection: true,
        }),
      )
      .mockResolvedValueOnce(
        jsonResponse({
          accessToken: makeToken({
            role: 'Doctor',
            facility_id: 'facility-2',
            facility_name: 'Bole Clinic',
            facility_type: 'Clinic',
            exp: futureExp,
          }),
          tokenType: 'Bearer',
          expiresAt: '2030-01-01T00:00:00.000Z',
          facilityId: 'facility-2',
          facilityName: 'Bole Clinic',
          facilityType: 'Clinic',
          refreshToken: 'refresh-1',
        }),
      )
    vi.stubGlobal('fetch', fetchMock)

    render(
      <StaffAuthFlow
        formId="test-login-form"
        onAuthenticated={onAuthenticated}
      />,
    )

    fill('Phone number', '0911000001')
    fill('Password', 'Passw0rd!')
    fireEvent.click(screen.getByRole('button', { name: 'Login' }))

    expect(
      await screen.findByRole('heading', { name: 'Verify your code' }),
    ).toBeInTheDocument()
    expect(screen.getByLabelText('Facility')).toHaveValue('')

    fill('Verification code', '123456')
    fireEvent.click(screen.getByRole('button', { name: 'Verify' }))
    expect(screen.getByRole('alert')).toHaveTextContent(
      'Select a facility to continue.',
    )
    expect(fetchMock).toHaveBeenCalledTimes(1)

    fireEvent.change(screen.getByLabelText('Facility'), {
      target: { value: 'facility-2' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Verify' }))

    await waitFor(() => expect(onAuthenticated).toHaveBeenCalledTimes(1))
    expect(fetchMock).toHaveBeenCalledTimes(2)
    const mfaBody = requestBody(fetchMock, 1)
    expect(mfaBody).toEqual({
      challengeId: 'challenge-1',
      code: '123456',
      facilityId: 'facility-2',
    })
    expect(onAuthenticated.mock.calls[0]?.[0]).toMatchObject({
      facilityId: 'facility-2',
      facilityName: 'Bole Clinic',
      facilityType: 'Clinic',
      refreshToken: 'refresh-1',
    })
    expect(sessionStorage.getItem('fyda.staff.refresh')).toBe('refresh-1')
    expect(localStorage.length).toBe(0)
  })

  it('switches to the temporary-password flow on a password-change-required 403', async () => {
    const onAuthenticated = vi.fn()
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(
        jsonResponse(
          {
            title: 'Password change required.',
            detail: 'Change the temporary password before signing in.',
          },
          403,
        ),
      )
      .mockResolvedValueOnce(jsonResponse(null, 204))
    vi.stubGlobal('fetch', fetchMock)

    render(
      <StaffAuthFlow
        formId="test-login-form"
        onAuthenticated={onAuthenticated}
      />,
    )

    fill('Phone number', '0911000001')
    fill('Password', 'TemporaryPassword1')
    fireEvent.click(screen.getByRole('button', { name: 'Login' }))

    expect(
      await screen.findByRole('heading', {
        name: 'Change temporary password',
      }),
    ).toBeInTheDocument()
    fill('New password', 'NewPassword123')
    fill('Confirm password', 'DifferentPassword1')
    fireEvent.click(screen.getByRole('button', { name: 'Change password' }))
    expect(screen.getByRole('alert')).toHaveTextContent(
      'Passwords do not match.',
    )
    expect(fetchMock).toHaveBeenCalledTimes(1)

    fill('Confirm password', 'NewPassword123')
    fireEvent.click(screen.getByRole('button', { name: 'Change password' }))

    expect(
      await screen.findByText(
        'Temporary password changed. Sign in with your new password.',
      ),
    ).toBeInTheDocument()
    expect(fetchMock).toHaveBeenCalledTimes(2)
    expect(fetchMock.mock.calls[1]?.[0]).toBe(
      '/api/v1/auth/staff/temporary-password/change',
    )
    expect(requestBody(fetchMock, 1)).toEqual({
      phoneNumber: '0911000001',
      temporaryPassword: 'TemporaryPassword1',
      newPassword: 'NewPassword123',
    })
    expect(onAuthenticated).not.toHaveBeenCalled()
  })

  it('supports accepting an SMS invitation', async () => {
    const fetchMock = vi.fn().mockResolvedValue(jsonResponse(null, 204))
    vi.stubGlobal('fetch', fetchMock)

    render(
      <StaffAuthFlow
        formId="test-login-form"
        onAuthenticated={vi.fn()}
      />,
    )

    fireEvent.click(screen.getByRole('button', { name: 'Have an invite code?' }))
    fill('Phone number', '0911000006')
    fill('Invite code', 'INVITE123')
    fill('New password', 'NewPassword123')
    fill('Confirm password', 'NewPassword123')
    fireEvent.click(screen.getByRole('button', { name: 'Set password' }))

    expect(
      await screen.findByText(
        'Invitation accepted. Sign in with your new password.',
      ),
    ).toBeInTheDocument()
    expect(fetchMock.mock.calls[0]?.[0]).toBe(
      '/api/v1/auth/staff/invite/accept',
    )
    expect(requestBody(fetchMock, 0)).toEqual({
      phoneNumber: '0911000006',
      inviteCode: 'INVITE123',
      newPassword: 'NewPassword123',
    })
  })

  it('supports the generic password-reset request and completion flow', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(
        jsonResponse(
          { challengeId: 'reset-1', expiresAt: '2030-01-01T00:00:00Z' },
          202,
        ),
      )
      .mockResolvedValueOnce(jsonResponse(null, 204))
    vi.stubGlobal('fetch', fetchMock)

    render(
      <StaffAuthFlow
        formId="test-login-form"
        onAuthenticated={vi.fn()}
      />,
    )

    fireEvent.click(screen.getByRole('button', { name: 'Forgot password?' }))
    fill('Phone number', '0911000004')
    fireEvent.click(screen.getByRole('button', { name: 'Send code' }))

    expect(
      await screen.findByRole('heading', { name: 'Enter reset code' }),
    ).toBeInTheDocument()
    expect(
      screen.getByText(
        'If an account exists for that phone number, a 6-digit code has been sent.',
      ),
    ).toBeInTheDocument()

    fill('Verification code', '654321')
    fill('New password', 'ResetPassword123')
    fill('Confirm password', 'ResetPassword123')
    fireEvent.click(screen.getByRole('button', { name: 'Reset password' }))

    expect(
      await screen.findByText(
        'Password reset complete. Sign in with your new password.',
      ),
    ).toBeInTheDocument()
    expect(fetchMock).toHaveBeenCalledTimes(2)
    expect(fetchMock.mock.calls[1]?.[0]).toBe(
      '/api/v1/auth/staff/password-reset/complete',
    )
    expect(requestBody(fetchMock, 1)).toEqual({
      challengeId: 'reset-1',
      code: '654321',
      newPassword: 'ResetPassword123',
    })
  })
})
