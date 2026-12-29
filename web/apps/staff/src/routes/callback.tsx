import { createFileRoute, redirect } from '@tanstack/react-router'
import { requestIdFromState } from '../lib/fayda-state'

/** The redirect URI registered with Fayda; forwards to the consent callback page. */
export const Route = createFileRoute('/callback')({
  validateSearch: (search: Record<string, unknown>): { state?: string; code?: string } => ({
    ...(typeof search.state === 'string' ? { state: search.state } : {}),
    ...(typeof search.code === 'string' ? { code: search.code } : {}),
  }),
  beforeLoad: ({ search }) => {
    throw redirect({
      to: '/consent/fayda/callback',
      search: {
        ...search,
        requestId: search.state ? requestIdFromState(search.state) : undefined,
      },
      replace: true,
    })
  },
})
