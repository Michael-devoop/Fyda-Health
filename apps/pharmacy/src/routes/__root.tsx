import { canAccessPharmacy, restoreAuthSession } from '@fyda/auth'
import { PageSkeleton } from '@fyda/ui/components/loading-states'
import {
  createRootRoute,
  Outlet,
  redirect,
  useLocation,
} from '@tanstack/react-router'
import { NotFoundBoundary, RouteErrorBoundary } from '../app/error-boundary'
import { PharmacyLayout } from '../app/layout'

function isPublicPath(pathname: string) {
  return pathname === '/login' || pathname === '/access-denied'
}

function RootLayout() {
  const pathname = useLocation({ select: (location) => location.pathname })

  if (isPublicPath(pathname)) {
    return <Outlet />
  }

  return (
    <PharmacyLayout>
      <Outlet />
    </PharmacyLayout>
  )
}

export const Route = createRootRoute({
  beforeLoad: async ({ location }) => {
    const pathname = location.pathname

    if (isPublicPath(pathname)) {
      const session = await restoreAuthSession()

      if (pathname === '/login' && session) {
        if (canAccessPharmacy(session.role)) {
          throw redirect({ to: '/' })
        }
        throw redirect({ to: '/access-denied' })
      }

      if (pathname === '/access-denied' && !session) {
        throw redirect({ to: '/login', search: { reason: 'required' } })
      }

      return
    }

    const session = await restoreAuthSession()
    if (!session) {
      throw redirect({ to: '/login', search: { reason: 'required' } })
    }
    if (!canAccessPharmacy(session.role)) {
      throw redirect({ to: '/access-denied' })
    }
  },
  component: RootLayout,
  notFoundComponent: NotFoundBoundary,
  errorComponent: RouteErrorBoundary,
  pendingComponent: PageSkeleton,
})
