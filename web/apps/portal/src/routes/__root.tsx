import {
  canAccessApp,
  clearAuthSession,
  getAuthSession,
  getSignOutReason,
  isSessionExpired,
  restoreAuthSession,
  signOut,
  useAuthSession,
} from '@fyda/auth'
import {
  createRootRoute,
  Link,
  Outlet,
  redirect,
  useLocation,
  useNavigate,
} from '@tanstack/react-router'
import { Home } from 'lucide-react'
import { useEffect } from 'react'
import { useTranslation } from '@fyda/i18n'
import { AppShell } from '@fyda/ui/components/app-shell'
import { NotFoundPage, RouteErrorPage } from '@fyda/ui/components/error-page'
import { PageSkeleton } from '@fyda/ui/components/loading-states'

function isAuthPage(pathname: string) {
  return pathname === '/login' || pathname === '/access-denied'
}

function RootLayout() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const pathname = useLocation({ select: (location) => location.pathname })
  const session = useAuthSession()

  useEffect(() => {
    if (isAuthPage(pathname) || session) return
    void navigate({
      to: '/login',
      search: { reason: getSignOutReason() },
      replace: true,
    })
  }, [navigate, pathname, session])

  if (isAuthPage(pathname)) {
    return <Outlet />
  }

  if (!session) return <PageSkeleton />

  return (
    <AppShell
      appName="Fyda Portal"
      appTagline="Patient access"
      title="Patient portal"
      navItems={[
        {
          title: t('common.home'),
          isActive: pathname === '/',
          node: (
            <Link to="/">
              <Home className="size-4" />
              <span>{t('common.home')}</span>
            </Link>
          ),
        },
      ]}
      homeHref="/"
      user={{
        name: session.fullName ?? session.phoneNumber ?? 'Patient',
        detail: 'Patient',
      }}
      onSignOut={() => {
        void signOut('manual')
      }}
    >
      <Outlet />
    </AppShell>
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
        if (canAccessApp('portal', session)) {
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
      if (canAccessApp('portal', session)) {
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
    if (!canAccessApp('portal', session)) {
      throw redirect({ to: '/access-denied' })
    }
  },
  component: RootLayout,
  notFoundComponent: () => <NotFoundPage />,
  errorComponent: RouteErrorPage,
  pendingComponent: PageSkeleton,
})
