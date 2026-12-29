import { afterEach, describe, expect, it, vi } from 'vitest'
import { isLocalMobileNumber, listPendingStaff, verifyStaff } from './staff'

const json = (body: unknown) => new Response(JSON.stringify(body))

afterEach(() => vi.unstubAllGlobals())

describe('staff api', () => {
  it('accepts only local mobile numbers', () => {
    expect(isLocalMobileNumber('0912345678')).toBe(true)
    expect(isLocalMobileNumber('+251912345678')).toBe(false)
  })

  it('lists only pending staff with their facility name', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async (url: string) =>
        url.endsWith('/facilities')
          ? json([{ facilityId: 'f1', name: 'Central' }])
          : json([
              { staffId: 's1', status: 'Inactive' },
              { staffId: 's2', status: 'Active' },
            ]),
      ),
    )

    expect(await listPendingStaff()).toEqual([
      { staffId: 's1', status: 'Inactive', facilityName: 'Central' },
    ])
  })

  it('sends the decision with the facility', async () => {
    const fetchMock = vi.fn(async () => json({}))
    vi.stubGlobal('fetch', fetchMock)

    await verifyStaff({ staffId: 's1', facilityId: 'f1' }, true)

    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/staff/s1/verify',
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({ isApproved: true, facilityId: 'f1' }),
      }),
    )
  })
})
