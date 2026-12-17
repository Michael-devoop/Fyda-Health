import { describe, expect, it } from 'vitest'
import {
  buildVitalsRequest,
  EMPTY_VITALS,
  type VitalsFormValues,
} from './intake-form'

function values(overrides: Partial<VitalsFormValues> = {}): VitalsFormValues {
  return { ...EMPTY_VITALS, ...overrides }
}

describe('buildVitalsRequest', () => {
  it('builds a full vitals request with the facility', () => {
    expect(
      buildVitalsRequest(
        values({
          weightKg: '62',
          heightCm: '165.5',
          systolic: '118',
          diastolic: '76',
          temperatureC: '38.2',
          pulseBpm: '88',
          oxygenPct: '98',
        }),
        'facility-1',
      ),
    ).toEqual({
      request: {
        weightKg: 62,
        heightCm: 165.5,
        bpSystolic: 118,
        bpDiastolic: 76,
        temperatureC: 38.2,
        pulseBpm: 88,
        oxygenSaturationPct: 98,
        facilityId: 'facility-1',
      },
      error: null,
    })
  })

  it('accepts a single vital sign', () => {
    expect(buildVitalsRequest(values({ temperatureC: '39.1' }))).toEqual({
      request: { temperatureC: 39.1 },
      error: null,
    })
  })

  it('requires at least one vital sign', () => {
    expect(buildVitalsRequest(values()).error).toBe('none')
  })

  it('requires both blood pressure values together', () => {
    expect(buildVitalsRequest(values({ systolic: '120' })).error).toBe(
      'bpPair',
    )
    expect(buildVitalsRequest(values({ diastolic: '80' })).error).toBe(
      'bpPair',
    )
  })

  it('rejects a systolic value that is not higher than diastolic', () => {
    expect(
      buildVitalsRequest(values({ systolic: '80', diastolic: '80' })).error,
    ).toBe('bpOrder')
  })

  it('rejects non-numeric and fractional count values', () => {
    expect(buildVitalsRequest(values({ weightKg: 'heavy' })).error).toBe(
      'invalid',
    )
    expect(buildVitalsRequest(values({ pulseBpm: '88.5' })).error).toBe(
      'invalid',
    )
    expect(buildVitalsRequest(values({ systolic: '118.2' })).error).toBe(
      'invalid',
    )
  })
})
