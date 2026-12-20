import {
  createRootRoute,
  Link,
  Outlet,
  useLocation,
} from '@tanstack/react-router'
import { Home, LogIn } from 'lucide-react'
import { useTranslation } from '@fyda/i18n'
import { AppShell } from '@fyda/ui/components/app-shell'
import { NotFoundPage, RouteErrorPage } from '@fyda/ui/components/error-page'
import { PageSkeleton } from '@fyda/ui/components/loading-states'

function RootLayout() {
  const { t } = useTranslation()
  const pathname = useLocation({ select: (location) => location.pathname })

  if (pathname === '/login') {
    return <Outlet />
  }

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
        {
          title: t('common.login'),
          isActive: pathname === '/login',
          node: (
            <Link to="/login">
              <LogIn className="size-4" />
              <span>{t('common.login')}</span>
            </Link>
          ),
        },
      ]}
    >
      <Outlet />
    </AppShell>
  )
}

export const Route = createRootRoute({
  component: RootLayout,
  notFoundComponent: () => <NotFoundPage />,
  errorComponent: RouteErrorPage,
  pendingComponent: PageSkeleton,
})
