export const DEFAULT_IDLE_TIMEOUT_MS = 15 * 60_000

const ACTIVITY_EVENTS = ['pointerdown', 'keydown', 'touchstart', 'scroll'] as const

export interface IdleWatcherOptions {
  timeoutMs: number
  onIdle: () => void
  target?: Window
  visibilityTarget?: Document
  now?: () => number
}

export function resolveIdleTimeoutMs(value?: string) {
  const parsed = Number(value)
  return Number.isFinite(parsed) && parsed > 0
    ? parsed
    : DEFAULT_IDLE_TIMEOUT_MS
}

export function watchIdle({
  timeoutMs,
  onIdle,
  target = window,
  visibilityTarget = document,
  now = Date.now,
}: IdleWatcherOptions) {
  let lastActivity = now()
  let timer: ReturnType<typeof setTimeout> | undefined
  let stopped = false

  const stop = () => {
    if (stopped) return
    stopped = true
    if (timer) clearTimeout(timer)
    for (const event of ACTIVITY_EVENTS) {
      target.removeEventListener(event, onActivity)
    }
    visibilityTarget.removeEventListener('visibilitychange', onVisibilityChange)
  }

  const checkIdle = () => {
    if (stopped) return
    const remaining = timeoutMs - (now() - lastActivity)
    if (remaining <= 0) {
      stop()
      onIdle()
      return
    }
    schedule()
  }

  const schedule = () => {
    if (stopped) return
    if (timer) clearTimeout(timer)
    timer = setTimeout(checkIdle, timeoutMs)
  }

  const onActivity = () => {
    if (stopped) return
    lastActivity = now()
    schedule()
  }

  const onVisibilityChange = () => {
    if (visibilityTarget.visibilityState === 'visible') checkIdle()
  }

  for (const event of ACTIVITY_EVENTS) {
    target.addEventListener(event, onActivity, { passive: true })
  }
  visibilityTarget.addEventListener('visibilitychange', onVisibilityChange)
  schedule()

  return stop
}
