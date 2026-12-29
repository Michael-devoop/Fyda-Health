import { canAccessApp, isSessionExpired } from '@fyda/auth'
import {
  createRootRoute,
  Link,
  Outlet,
  redirect,
  useLocation,
  useNavigate,
} from '@tanstack/react-router'
import {
  CheckCircle2,
  ClipboardList,
  ConciergeBell,
  FilePenLine,
  FlaskConical,
  LayoutDashboard,
  ListOrdered,
  Pill,
  UserPlus,
  UsersRound,
} from 'lucide-react'
import { useTranslation } from '@fyda/i18n'
import {
  AppShell,
  type AppShellNavItem,
  type AppShellNavSection,
} from '@fyda/ui/components/app-shell'
import { NotFoundPage, RouteErrorPage } from '@fyda/ui/components/error-page'
import { PageSkeleton } from '@fyda/ui/components/loading-states'
import { useEffect } from 'react'
import { resolveIdleTimeoutMs, watchIdle } from '../lib/idle'
import { parseLabView } from '../lib/lab-data'
import {
  canManageConsent,
  hasPermission,
  staffHomePath,
  staffMenuSections,
  type StaffSectionId,
} from '../lib/roles'
import {
  clearSession,
  getSignOutReason,
  getStaffSession,
  restoreStaffSession,
  signOutSession,
  useStaffSession,
  type StaffSession,
} from '../lib/session'

function isPublicPath(pathname: string) {
  return (
    pathname === '/login' ||
    pathname === '/consent/fayda/callback' ||
    pathname === '/callback' ||
    pathname.startsWith('/consent/approval/')
  )
}

function staffHomeRedirect(session: StaffSession): never {
  const home = staffHomePath(session)
  if (home === '/lab') {
    throw redirect({ to: '/lab', search: { view: 'dashboard' } })
  }
  throw redirect({ to: home })
}

function RootLayout() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const pathname = useLocation({ select: (location) => location.pathname })
  const labView = useLocation({
    select: (location) =>
      parseLabView((location.search as { view?: unknown }).view),
  })
  const session = useStaffSession()

  useEffect(() => {
    if (isPublicPath(pathname) || pathname === '/access-denied' || session) {
      return
    }
    void navigate({
      to: '/login',
      search: { reason: getSignOutReason() },
      replace: true,
    })
  }, [navigate, pathname, session])

  useEffect(() => {
    if (!session) return
    return watchIdle({
      timeoutMs: resolveIdleTimeoutMs(import.meta.env.VITE_IDLE_TIMEOUT_MS),
      onIdle: () => {
        void signOutSession('idle')
      },
    })
  }, [session])

  if (isPublicPath(pathname) || pathname === '/access-denied') {
    return <Outlet />
  }

  if (!session) return <PageSkeleton />

  const canOpenClinical = hasPermission(session, 'clinical:view')
  const canOpenLab = hasPermission(session, 'lab:manage')
  const canOpenPatients = canManageConsent(session)
  const canOpenIntake = hasPermission(session, 'intake:manage')
  const sectionIds = staffMenuSections(session)

  const labNavItems: AppShellNavItem[] = [
    {
      title: t('lab.nav.dashboard'),
      isActive: pathname === '/lab' && labView === 'dashboard',
      node: (
        <Link to="/lab" search={{ view: 'dashboard' }}>
          <LayoutDashboard className="size-4" />
          <span>{t('lab.nav.dashboard')}</span>
        </Link>
      ),
    },
    {
      title: t('lab.nav.openOrders'),
      isActive: pathname === '/lab' && labView === 'open',
      node: (
        <Link to="/lab" search={{ view: 'open' }}>
          <ListOrdered className="size-4" />
          <span>{t('lab.nav.openOrders')}</span>
        </Link>
      ),
    },
    {
      title: t('lab.nav.completed'),
      isActive: pathname === '/lab' && labView === 'completed',
      node: (
        <Link to="/lab" search={{ view: 'completed' }}>
          <CheckCircle2 className="size-4" />
          <span>{t('lab.nav.completed')}</span>
        </Link>
      ),
    },
    {
      title: t('lab.nav.corrections'),
      isActive: pathname === '/lab' && labView === 'corrections',
      node: (
        <Link to="/lab" search={{ view: 'corrections' }}>
          <FilePenLine className="size-4" />
          <span>{t('lab.nav.corrections')}</span>
        </Link>
      ),
    },
  ]

  const dashboardNavItem: AppShellNavItem = {
    title: t('deskDashboard.nav'),
    isActive: pathname === '/',
    node: (
      <Link to="/">
        <LayoutDashboard className="size-4" />
        <span>{t('deskDashboard.nav')}</span>
      </Link>
    ),
  }

  const frontDeskNavItem: AppShellNavItem = {
    title: t('frontDesk.nav'),
    isActive: pathname === '/front-desk',
    node: (
      <Link to="/front-desk">
        <ConciergeBell className="size-4" />
        <span>{t('frontDesk.nav')}</span>
      </Link>
    ),
  }

  const intakeNavItem: AppShellNavItem = {
    title: t('intake.nav'),
    isActive: pathname === '/intake',
    node: (
      <Link to="/intake">
        <ClipboardList className="size-4" />
        <span>{t('intake.nav')}</span>
      </Link>
    ),
  }

  const patientsNavItem: AppShellNavItem = {
    title: t('doctor.patients'),
    isActive: pathname === '/patients' || pathname.startsWith('/consent/'),
    node: (
      <Link to="/patients">
        <UsersRound className="size-4" />
        <span>{t('doctor.patients')}</span>
      </Link>
    ),
  }

  const doctorNavItems: AppShellNavItem[] = [
    {
      title: t('doctor.dashboard'),
      isActive: pathname === '/clinical',
      node: (
        <Link to="/clinical">
          <LayoutDashboard className="size-4" />
          <span>{t('doctor.dashboard')}</span>
        </Link>
      ),
    },
    {
      title: t('doctor.myQueue'),
      isActive: pathname === '/queue',
      node: (
        <Link to="/queue">
          <ListOrdered className="size-4" />
          <span>{t('doctor.myQueue')}</span>
        </Link>
      ),
    },
    {
      title: t('doctor.labResults'),
      isActive: pathname === '/lab-results',
      node: (
        <Link to="/lab-results">
          <FlaskConical className="size-4" />
          <span>{t('doctor.labResults')}</span>
        </Link>
      ),
    },
    {
      title: t('doctor.prescriptions'),
      isActive: pathname === '/prescriptions',
      node: (
        <Link to="/prescriptions">
          <Pill className="size-4" />
          <span>{t('doctor.prescriptions')}</span>
        </Link>
      ),
    },
    ...(canOpenPatients ? [patientsNavItem] : []),
  ]

  const frontDeskNavItems: AppShellNavItem[] = [
    dashboardNavItem,
    ...(canOpenIntake ? [frontDeskNavItem, intakeNavItem] : []),
    ...(canOpenPatients ? [patientsNavItem] : []),
  ]

  const teamNavItem: AppShellNavItem = {
    title: 'Staff',
    isActive: pathname === '/team',
    node: (
      <Link to="/team">
        <UserPlus className="size-4" />
        <span>Staff</span>
      </Link>
    ),
  }

  const facilityAdminNavItems: AppShellNavItem[] = [
    dashboardNavItem,
    teamNavItem,
    ...(canOpenPatients ? [patientsNavItem] : []),
  ]

  const sectionItems: Record<StaffSectionId, AppShellNavItem[]> = {
    frontDesk: frontDeskNavItems,
    doctor: doctorNavItems,
    lab: labNavItems,
    facilityAdmin: facilityAdminNavItems,
  }

  const navSections: AppShellNavSection[] = sectionIds
    .map((id) => ({
      id,
      label: t(`staffNav.${id}`),
      items: sectionItems[id],
    }))
    .filter((section) => section.items.length > 0)

  const workspaceTitle =
    sectionIds.length > 1
      ? 'Staff workspace'
      : canOpenLab
        ? t('lab.workspace')
        : canOpenClinical
          ? t('doctor.workspace')
          : 'Staff'

  return (
    <AppShell
      appName="Fyda Staff"
      appTagline={
        sectionIds.length > 1
          ? 'Staff workspace'
          : canOpenLab
            ? t('lab.workspace')
            : canOpenClinical
              ? t('doctor.workspace')
              : 'Clinical workspace'
      }
      title={workspaceTitle}
      navItemClassName="h-10 rounded-xl px-3 text-[13px] text-[#48657C] hover:bg-[#EEF8FF] hover:text-[#0077CC] data-[active=true]:bg-[#0099FF] data-[active=true]:font-semibold data-[active=true]:text-[#052337] data-[active=true]:shadow-sm data-[active=true]:hover:bg-[#0099FF] data-[active=true]:hover:text-[#052337]"
      navSections={navSections}
      homeHref={canOpenLab ? '/lab' : canOpenClinical ? '/clinical' : '/'}
      user={{
        name:
          session.fullName ??
          session.phoneNumber ??
          session.role ??
          'Signed in',
        detail: `${session.roles.join(', ') || 'Unknown role'} · ${
          session.facilityName ?? 'Signed in'
        }`,
      }}
      onLock={() => {
        void signOutSession('locked')
      }}
      onSignOut={() => {
        void signOutSession('manual')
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
      const existing = getStaffSession()
      if (existing && isSessionExpired(existing)) {
        clearSession('expired')
        return
      }
      const session = await restoreStaffSession()
      if (session) {
        if (!canAccessApp('staff', session)) {
          throw redirect({ to: '/access-denied' })
        }
        staffHomeRedirect(session)
      }
      return
    }

    if (pathname === '/access-denied') {
      const existing = getStaffSession()
      if (existing && isSessionExpired(existing)) {
        clearSession('expired')
        throw redirect({ to: '/login', search: { reason: 'expired' } })
      }
      const session = await restoreStaffSession()
      if (!session) {
        throw redirect({ to: '/login', search: { reason: 'required' } })
      }
      if (canAccessApp('staff', session)) {
        staffHomeRedirect(session)
      }
      return
    }

    if (isPublicPath(pathname)) return

    const existing = getStaffSession()
    if (existing && isSessionExpired(existing)) {
      clearSession('expired')
      throw redirect({ to: '/login', search: { reason: 'expired' } })
    }

    const session = await restoreStaffSession()
    if (!session) {
      throw redirect({ to: '/login', search: { reason: 'required' } })
    }
    if (!canAccessApp('staff', session)) {
      throw redirect({ to: '/access-denied' })
    }

    if (pathname === '/') {
      const home = staffHomePath(session)
      if (home === '/lab') {
        throw redirect({ to: '/lab', search: { view: 'dashboard' } })
      }
      if (home !== '/') throw redirect({ to: home })
    }
  },
  component: RootLayout,
  notFoundComponent: () => <NotFoundPage />,
  errorComponent: RouteErrorPage,
  pendingComponent: PageSkeleton,
})
