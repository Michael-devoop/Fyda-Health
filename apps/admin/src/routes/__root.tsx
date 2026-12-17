import {
  createRootRoute,
  Link,
  Outlet,
  useLocation,
} from '@tanstack/react-router'
import {
  Building2,
  Home,
  LogIn,
  Pill,
  ScrollText,
  Settings2,
  UsersRound,
} from 'lucide-react'
import { useTranslation } from '@fyda/i18n'
import { AppShell } from '@fyda/ui/components/app-shell'
import { NotFoundPage, RouteErrorPage } from '@fyda/ui/components/error-page'
import { PageSkeleton } from '@fyda/ui/components/loading-states'

function RootLayout() {
  const { t } = useTranslation()
  const pathname = useLocation({ select: (location) => location.pathname })

  return (
    <AppShell
      appName="Fyda Admin"
      appTagline="Operations console"
      title="Admin"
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
          title: 'Facilities',
          isActive: pathname === '/facilities',
          node: (
            <Link to="/facilities">
              <Building2 className="size-4" />
              <span>Facilities</span>
            </Link>
          ),
        },
        {
          title: 'Staff',
          isActive: pathname === '/staff',
          node: (
            <Link to="/staff">
              <UsersRound className="size-4" />
              <span>Staff</span>
            </Link>
          ),
        },
        {
          title: 'Drug catalog',
          isActive: pathname === '/drugs',
          node: (
            <Link to="/drugs">
              <Pill className="size-4" />
              <span>Drug catalog</span>
            </Link>
          ),
        },
        {
          title: 'Policies',
          isActive: pathname === '/policies',
          node: (
            <Link to="/policies">
              <Settings2 className="size-4" />
              <span>Policies</span>
            </Link>
          ),
        },
        {
          title: 'Audit trail',
          isActive: pathname === '/audit',
          node: (
            <Link to="/audit">
              <ScrollText className="size-4" />
              <span>Audit trail</span>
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
