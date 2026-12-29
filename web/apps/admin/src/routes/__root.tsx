import {
  canAccessApp,
  clearAuthSession,
  getAuthSession,
  getSignOutReason,
  isSessionExpired,
  restoreAuthSession,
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
import { useTranslation } from '@fyda/i18n'
import { AppShell } from '@fyda/ui/components/app-shell'
import { NotFoundPage, RouteErrorPage } from '@fyda/ui/components/error-page'
import { PageSkeleton } from '@fyda/ui/components/loading-states'
import {
  BellRing,
  Building2,
  ClipboardCheck,
  Home,
  Pill,
  ScrollText,
  Settings,
  Settings2,
  TriangleAlert,
  UserRoundCheck,
  UsersRound,
} from 'lucide-react'
import { useEffect } from 'react'
import { AdminTopbar } from '../components/admin-topbar'
import { pendingCount } from '../lib/approvals-data'
import { useApprovals } from '../lib/approvals-store'

const PAGE_KEYS = {
  '/': 'home',
  '/approvals': 'approvals',
  '/facilities': 'facilities',
  '/staff': 'staffVerification',
  '/drugs': 'drugCatalog',
  '/users': 'usersRoles',
  '/policies': 'policies',
  '/audit': 'auditTrail',
  '/alerts': 'alerts',
  '/incidents': 'incidents',
  '/settings': 'settings',
  '/login': 'signIn',
} as const

function isPublicPath(pathname: string) {
  return pathname === '/login'
}

function isAuthPage(pathname: string) {
  return pathname === '/login' || pathname === '/access-denied'
}

function RootLayout() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const pathname = useLocation({ select: (location) => location.pathname })
  const session = useAuthSession()
  const approvals = useApprovals()
  const pendingApprovals = pendingCount(approvals)

  useEffect(() => {
    if (isAuthPage(pathname) || session) return
    void navigate({
      to: '/login',
      search: { reason: getSignOutReason() },
      replace: true,
    })
  }, [navigate, pathname, session])

  const nav = [
    { to: '/', key: 'home', icon: Home },
    { to: '/approvals', key: 'approvals', icon: ClipboardCheck, badge: pendingApprovals },
    { to: '/facilities', key: 'facilities', icon: Building2 },
    { to: '/staff', key: 'staffVerification', icon: UserRoundCheck },
    { to: '/drugs', key: 'drugCatalog', icon: Pill },
    { to: '/users', key: 'usersRoles', icon: UsersRound },
    { to: '/policies', key: 'policies', icon: Settings2 },
    { to: '/audit', key: 'auditTrail', icon: ScrollText },
    { to: '/alerts', key: 'alerts', icon: BellRing },
    { to: '/incidents', key: 'incidents', icon: TriangleAlert },
    { to: '/settings', key: 'settings', icon: Settings },
  ] as const

  const pageKey =
    PAGE_KEYS[pathname as keyof typeof PAGE_KEYS] ??
    (pathname.startsWith('/approvals/') ? 'approvals' : undefined)
  const title = pageKey ? t(`admin.nav.${pageKey}`) : t('admin.console')

  if (isAuthPage(pathname)) return <Outlet />

  if (!session) return <PageSkeleton />

  const canViewAdminNavigation = canAccessApp('admin', session)

  return (
    <AppShell
      appName="Fyda Health"
      appTagline={t('admin.roles.systemAdmin')}
      title={title}
      subtitle={t('admin.topbar.consoleSubtitle')}
      navItemClassName="h-10 rounded-xl px-3 text-[13px] text-[#48657C] hover:bg-[#EEF8FF] hover:text-[#0077CC] data-[active=true]:bg-[#0099FF] data-[active=true]:font-semibold data-[active=true]:text-[#052337] data-[active=true]:shadow-sm data-[active=true]:hover:bg-[#0099FF] data-[active=true]:hover:text-[#052337]"
      topBarActions={<AdminTopbar />}
      languageSwitcher={<span className="hidden" />}
      navItems={
        canViewAdminNavigation
          ? nav.map((item) => {
              const Icon = item.icon
              const active =
                pathname === item.to ||
                (item.to !== '/' && pathname.startsWith(`${item.to}/`))
              return {
                title: t(`admin.nav.${item.key}`),
                isActive: active,
                node: (
                  <Link to={item.to}>
                    <Icon aria-hidden="true" />
                    <span>{t(`admin.nav.${item.key}`)}</span>
                    {'badge' in item && item.badge > 0 ? (
                      <span className="group-data-[collapsible=icon]:hidden ml-auto grid min-w-6 place-items-center rounded-full bg-[#E4F0F8] px-1.5 py-0.5 text-[11px] font-bold text-[#0077CC]">
                        <span aria-hidden="true">{item.badge}</span>
                        <span className="sr-only">
                          {item.badge} {t('admin.topbar.pendingApprovals')}
                        </span>
                      </span>
                    ) : null}
                  </Link>
                ),
              }
            })
          : []
      }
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
        if (canAccessApp('admin', session)) {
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
      if (canAccessApp('admin', session)) {
        throw redirect({ to: '/' })
      }
      return
    }

    if (isPublicPath(pathname)) return

    const existing = getAuthSession()
    if (existing && isSessionExpired(existing)) {
      clearAuthSession('expired')
      throw redirect({ to: '/login', search: { reason: 'expired' } })
    }

    const session = await restoreAuthSession()
    if (!session) {
      throw redirect({ to: '/login', search: { reason: 'required' } })
    }
    if (!canAccessApp('admin', session)) {
      throw redirect({ to: '/access-denied' })
    }
  },
  component: RootLayout,
  notFoundComponent: () => <NotFoundPage />,
  errorComponent: RouteErrorPage,
  pendingComponent: PageSkeleton,
})
