import { useEffect, useState } from 'react'

export function formatAccessTime(totalSeconds: number) {
  const clamped = Math.max(0, Math.floor(totalSeconds))
  const minutes = Math.floor(clamped / 60)
  const seconds = clamped % 60
  return `${minutes}:${seconds.toString().padStart(2, '0')}`
}

export function useCountdown(expiresAt?: string) {
  const [now, setNow] = useState(() => Date.now())

  useEffect(() => {
    if (!expiresAt) return
    const tick = () => setNow(Date.now())
    tick()
    const intervalId = window.setInterval(tick, 1000)
    return () => window.clearInterval(intervalId)
  }, [expiresAt])

  if (!expiresAt) return 0
  const remainingMs = Date.parse(expiresAt) - Math.max(now, Date.now())
  return Math.max(0, Math.ceil(remainingMs / 1000))
}
