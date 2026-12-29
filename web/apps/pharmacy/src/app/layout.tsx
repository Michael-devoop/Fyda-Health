import {
  getSignOutReason,
  roleDisplayName,
  signOut,
  useAuthSession,
} from '@fyda/auth'
import { useTranslation } from '@fyda/i18n'
import { AppShell, type AppShellNavItem } from '@fyda/ui/components/app-shell'
import { Link, useLocation, useNavigate } from '@tanstack/react-router'
import {
  ClipboardList,
  History,
  LayoutDashboard,
  UserRoundCog,
  UsersRound,
} from 'lucide-react'
import { type ReactNode, useEffect } from 'react'
import { PharmacyLanguageToggle } from '../components/shared/pharmacy-language-toggle'
import { PharmacyNotifications } from '../components/shared/pharmacy-notifications'
import { PHARMACY_HUB_SHELL_CLASS } from '../components/shared/pharmacy-hub-ui'
import { isPharmacyFacilityAdmin } from '../lib/route-guards'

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

  const facilityAdmin = isPharmacyFacilityAdmin(session)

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
      title: t('pharmacy.nav.findPatient'),
      isActive: pathname === '/patients' || pathname === '/prescriptions',
      node: (
        <Link to="/patients">
          <UsersRound className="size-4" />
          <span>{t('pharmacy.nav.findPatient')}</span>
        </Link>
      ),
    },
    {
      title: t('pharmacy.nav.dispenseLog'),
      isActive: pathname === '/dispense-log' || pathname === '/dispense',
      node: (
        <Link to="/dispense-log">
          <ClipboardList className="size-4" />
          <span>{t('pharmacy.nav.dispenseLog')}</span>
        </Link>
      ),
    },
    {
      title: t('pharmacy.nav.medicationHistory'),
      isActive: pathname === '/medication-history',
      node: (
        <Link to="/medication-history">
          <History className="size-4" />
          <span>{t('pharmacy.nav.medicationHistory')}</span>
        </Link>
      ),
    },
  ]

  if (facilityAdmin) {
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

  const workspace = facilityAdmin
    ? t('pharmacy.workspaceAdmin')
    : t('pharmacy.workspace')

  return (
    <AppShell
      appName={t('pharmacy.appName')}
      appTagline={workspace}
      title={workspace}
      navItems={navItems}
      topBarActions={<PharmacyNotifications />}
      languageSwitcher={<PharmacyLanguageToggle />}
      homeHref="/"
      user={{
        name:
          session.fullName ??
          session.phoneNumber ??
          roleDisplayName(session.role) ??
          'Signed in',
        detail: `${session.roles.map(roleDisplayName).join(', ') || 'Unknown role'} · ${
          session.facilityName ?? t('pharmacy.signedIn')
        }`,
      }}
      onSignOut={() => {
        void signOut('manual')
      }}
    >
      <div className={PHARMACY_HUB_SHELL_CLASS}>{children}</div>
    </AppShell>
  )
}
