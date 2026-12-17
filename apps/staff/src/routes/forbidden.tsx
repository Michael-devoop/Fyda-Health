import { createFileRoute } from '@tanstack/react-router'
import { ForbiddenPage } from '@fyda/ui/components/error-page'

export const Route = createFileRoute('/forbidden')({
  component: ForbiddenRoute,
})

function ForbiddenRoute() {
  return <ForbiddenPage homeHref="/" />
}
