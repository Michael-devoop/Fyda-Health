import { useEffect, useRef, useState } from 'react'

export function remainingMilliseconds(
  expiresAt: string,
  now = Date.now(),
): number {
  const expires = Date.parse(expiresAt)
  if (Number.isNaN(expires)) return 0
  return Math.max(0, expires - now)
}

export function formatCountdown(milliseconds: number): string {
  const totalSeconds = Math.max(0, Math.ceil(milliseconds / 1000))
  const minutes = Math.floor(totalSeconds / 60)
  const seconds = totalSeconds % 60
  return `${minutes}:${String(seconds).padStart(2, '0')}`
}

export function useCountdown(expiresAt: string, onExpire?: () => void) {
  const [remaining, setRemaining] = useState(() =>
    remainingMilliseconds(expiresAt),
  )
  const onExpireRef = useRef(onExpire)
  const firedRef = useRef(false)

  useEffect(() => {
    onExpireRef.current = onExpire
  }, [onExpire])

  useEffect(() => {
    firedRef.current = false

    function update() {
      const next = remainingMilliseconds(expiresAt)
      setRemaining(next)
      if (next === 0 && !firedRef.current) {
        firedRef.current = true
        onExpireRef.current?.()
      }
    }

    update()
    const interval = window.setInterval(update, 1000)
    return () => window.clearInterval(interval)
  }, [expiresAt])

  return remaining
}
