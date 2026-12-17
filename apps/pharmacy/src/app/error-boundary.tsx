import { NotFoundPage, RouteErrorPage } from '@fyda/ui/components/error-page'

export function RouteErrorBoundary({ reset }: { reset?: () => void }) {
  return <RouteErrorPage reset={reset} />
}

export function NotFoundBoundary() {
  return <NotFoundPage homeHref="/" />
}
