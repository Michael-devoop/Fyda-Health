import {
  canAccessApp,
  clearAuthSession,
  getAuthSession,
  isSessionExpired,
  restoreAuthSession,
} from '@fyda/auth'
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

    if (pathname === '/login') {
      const existing = getAuthSession()
      if (existing && isSessionExpired(existing)) {
        clearAuthSession('expired')
        return
      }
      const session = await restoreAuthSession()
      if (session) {
        if (canAccessApp('pharmacy', session)) {
          throw redirect({ to: '/' })
        }
        throw redirect({ to: '/access-denied' })
      }
      return
    }

    if (pathname === '/access-denied') {
      const existing = getAuthSession()
      if (existing && isSessionExpired(existing)) {
        clearAuthSession('expired')
        throw redirect({ to: '/login', search: { reason: 'expired' } })
      }
      const session = await restoreAuthSession()
      if (!session) {
        throw redirect({ to: '/login', search: { reason: 'required' } })
      }
      if (canAccessApp('pharmacy', session)) {
        throw redirect({ to: '/' })
      }
      return
    }

    const existing = getAuthSession()
    if (existing && isSessionExpired(existing)) {
      clearAuthSession('expired')
      throw redirect({ to: '/login', search: { reason: 'expired' } })
    }

    const session = await restoreAuthSession()
    if (!session) {
      throw redirect({ to: '/login', search: { reason: 'required' } })
    }
    if (!canAccessApp('pharmacy', session)) {
      throw redirect({ to: '/access-denied' })
    }
  },
  component: RootLayout,
  notFoundComponent: NotFoundBoundary,
  errorComponent: RouteErrorBoundary,
  pendingComponent: PageSkeleton,
})
