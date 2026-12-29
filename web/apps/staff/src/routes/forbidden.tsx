import { createFileRoute, redirect } from '@tanstack/react-router'

export const Route = createFileRoute('/forbidden')({
  beforeLoad: () => {
    throw redirect({ to: '/access-denied' })
  },
  component: () => null,
})
