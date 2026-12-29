import { describe, expect, it } from 'vitest'
import { requestIdFromState } from './fayda-state'

describe('requestIdFromState', () => {
  it('reads the request id from the state', () => {
    expect(requestIdFromState('0123456789abcdef0123456789abcdef.random')).toBe(
      '01234567-89ab-cdef-0123-456789abcdef',
    )
  })

  it('rejects a state without a request id', () => {
    expect(requestIdFromState('random')).toBeUndefined()
  })
})
