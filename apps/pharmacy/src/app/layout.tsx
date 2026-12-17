import {
  clearAuthSession,
  getSignOutReason,
  hasPharmacyAdminAccess,
  useAuthSession,
} from '@fyda/auth'
import { useTranslation } from '@fyda/i18n'
import { AppShell, type AppShellNavItem } from '@fyda/ui/components/app-shell'
import { Link, useLocation, useNavigate } from '@tanstack/react-router'
import {
  CalendarDays,
  LayoutDashboard,
  PackageCheck,
  Pill,
  UserRoundCog,
  UsersRound,
} from 'lucide-react'
import { type ReactNode, useEffect } from 'react'

export function PharmacyLayout({ children }: { children: ReactNode }) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const session = useAuthSession()
  const pathname = useLocation({ select: (location) => location.pathname })

  useEffect(() => {
    if (session) return
    void navigate({
      to: '/login',
      search: { reason: getSignOutReason() },
      replace: true,
    })
  }, [navigate, session])

  if (!session) return null

  const navItems: AppShellNavItem[] = [
    {
      title: t('pharmacy.nav.dashboard'),
      isActive: pathname === '/',
      node: (
        <Link to="/">
          <LayoutDashboard className="size-4" />
          <span>{t('pharmacy.nav.dashboard')}</span>
        </Link>
      ),
    },
    {
      title: t('pharmacy.nav.patients'),
      isActive: pathname === '/patients',
      node: (
        <Link to="/patients">
          <UsersRound className="size-4" />
          <span>{t('pharmacy.nav.patients')}</span>
        </Link>
      ),
    },
    {
      title: t('pharmacy.nav.prescriptions'),
      isActive: pathname === '/prescriptions',
      node: (
        <Link to="/prescriptions">
          <Pill className="size-4" />
          <span>{t('pharmacy.nav.prescriptions')}</span>
        </Link>
      ),
    },
    {
      title: t('pharmacy.nav.dispense'),
      isActive: pathname === '/dispense',
      node: (
        <Link to="/dispense">
          <PackageCheck className="size-4" />
          <span>{t('pharmacy.nav.dispense')}</span>
        </Link>
      ),
    },
    {
      title: t('pharmacy.nav.schedule'),
      isActive: pathname === '/schedule',
      node: (
        <Link to="/schedule">
          <CalendarDays className="size-4" />
          <span>{t('pharmacy.nav.schedule')}</span>
        </Link>
      ),
    },
  ]

  if (hasPharmacyAdminAccess(session.role)) {
    navItems.push({
      title: t('pharmacy.nav.staff'),
      isActive: pathname === '/staff',
      node: (
        <Link to="/staff">
          <UserRoundCog className="size-4" />
          <span>{t('pharmacy.nav.staff')}</span>
        </Link>
      ),
    })
  }

  const workspace =
    session.role === 'PharmacyAdmin'
      ? t('pharmacy.workspaceAdmin')
      : t('pharmacy.workspace')

  return (
    <AppShell
      appName={t('pharmacy.appName')}
      appTagline={workspace}
      title={workspace}
      navItems={navItems}
      homeHref="/"
      user={{
        name: session.fullName ?? session.phoneNumber ?? session.role,
        detail: `${session.role} · ${session.facilityName ?? t('pharmacy.signedIn')}`,
      }}
      onSignOut={() => clearAuthSession('manual')}
    >
      {children}
    </AppShell>
  )
}
