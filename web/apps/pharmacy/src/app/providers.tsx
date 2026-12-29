import { onAuthSessionCleared } from '@fyda/auth'
import { QueryClientProvider } from '@tanstack/react-query'
import { type ReactNode, useEffect } from 'react'
import { queryClient } from '../lib/query-client'

export function AppProviders({ children }: { children: ReactNode }) {
  useEffect(() => onAuthSessionCleared(() => queryClient.clear()), [])

  return (
    <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
  )
}
