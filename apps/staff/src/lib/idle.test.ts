import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { resolveIdleTimeoutMs, watchIdle } from './idle'

describe('idle sign-out', () => {
  beforeEach(() => {
    vi.useFakeTimers()
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  it('fires after the configured idle timeout', () => {
    const onIdle = vi.fn()
    const stop = watchIdle({ timeoutMs: 1_000, onIdle })

    vi.advanceTimersByTime(999)
    expect(onIdle).not.toHaveBeenCalled()

    vi.advanceTimersByTime(1)
    expect(onIdle).toHaveBeenCalledTimes(1)
    stop()
  })

  it('restarts the timer when the user is active', () => {
    const onIdle = vi.fn()
    const stop = watchIdle({ timeoutMs: 1_000, onIdle })

    vi.advanceTimersByTime(800)
    window.dispatchEvent(new Event('keydown'))
    vi.advanceTimersByTime(800)
    expect(onIdle).not.toHaveBeenCalled()

    vi.advanceTimersByTime(200)
    expect(onIdle).toHaveBeenCalledTimes(1)
    stop()
  })

  it('stops watching after cleanup', () => {
    const onIdle = vi.fn()
    const stop = watchIdle({ timeoutMs: 1_000, onIdle })

    stop()
    vi.advanceTimersByTime(5_000)

    expect(onIdle).not.toHaveBeenCalled()
  })

  it('falls back to fifteen minutes when the env value is invalid', () => {
    expect(resolveIdleTimeoutMs(undefined)).toBe(15 * 60_000)
    expect(resolveIdleTimeoutMs('nope')).toBe(15 * 60_000)
    expect(resolveIdleTimeoutMs('2500')).toBe(2_500)
  })
})
