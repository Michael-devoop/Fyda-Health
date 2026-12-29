import { signOut as endSession, useAuthSession } from '@fyda/auth'
import { Link, useNavigate } from '@tanstack/react-router'
import { useTranslation } from '@fyda/i18n'
import {
  Bell,
  CheckCheck,
  ChevronDown,
  Globe,
  LogOut,
  UserRound,
} from 'lucide-react'
import { useEffect, useRef, useState } from 'react'

function adminInitials(name: string) {
  const initials = name
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? '')
    .join('')
  return initials || 'SA'
}

function AdminTopbar() {
  const { t, i18n } = useTranslation()
  const navigate = useNavigate()
  const session = useAuthSession()
  const displayName =
    session?.fullName?.trim() || session?.phoneNumber || 'System administrator'
  const [openMenu, setOpenMenu] = useState<'notifications' | 'account' | null>(
    null,
  )
  const containerRef = useRef<HTMLDivElement>(null)
  const language = i18n.resolvedLanguage === 'am' ? 'am' : 'en'

  useEffect(() => {
    if (!openMenu) return
    const onPointerDown = (event: PointerEvent) => {
      if (!containerRef.current?.contains(event.target as Node)) {
        setOpenMenu(null)
      }
    }
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setOpenMenu(null)
    }
    document.addEventListener('pointerdown', onPointerDown)
    document.addEventListener('keydown', onKeyDown)
    return () => {
      document.removeEventListener('pointerdown', onPointerDown)
      document.removeEventListener('keydown', onKeyDown)
    }
  }, [openMenu])

  const changeLanguage = (next: 'en' | 'am') => {
    if (next !== language) void i18n.changeLanguage(next)
  }

  const signOut = () => {
    setOpenMenu(null)
    void endSession('manual')
    void navigate({
      to: '/login',
      search: { reason: 'manual' },
      replace: true,
    })
  }

  return (
    <div ref={containerRef} className="flex items-center gap-1.5">
      <fieldset
        aria-label={t('admin.topbar.language')}
        className="m-0 hidden min-w-0 items-center gap-0.5 rounded-full border border-[#D9E8F5] bg-[#F4FAFE] p-0.5 sm:flex"
      >
        <Globe
          aria-hidden="true"
          className="ml-2 size-3.5 text-[#4E6B80]"
        />
        <button
          type="button"
          aria-pressed={language === 'en'}
          onClick={() => changeLanguage('en')}
          className={
            language === 'en'
              ? 'rounded-full bg-[#FDFDFE] px-2.5 py-1 text-xs font-semibold text-[#0077CC] shadow-sm'
              : 'rounded-full px-2.5 py-1 text-xs font-medium text-[#526F84] hover:text-[#0077CC]'
          }
        >
          {t('language.en')}
        </button>
        <button
          type="button"
          aria-pressed={language === 'am'}
          onClick={() => changeLanguage('am')}
          className={
            language === 'am'
              ? 'rounded-full bg-[#FDFDFE] px-2.5 py-1 text-xs font-semibold text-[#0077CC] shadow-sm'
              : 'rounded-full px-2.5 py-1 text-xs font-medium text-[#526F84] hover:text-[#0077CC]'
          }
        >
          {t('language.am')}
        </button>
      </fieldset>

      <div className="relative">
        <button
          type="button"
          aria-label={t('admin.topbar.notifications')}
          aria-haspopup="true"
          aria-expanded={openMenu === 'notifications'}
          onClick={() =>
            setOpenMenu((current) =>
              current === 'notifications' ? null : 'notifications',
            )
          }
          className="relative grid size-10 place-items-center rounded-full text-[#526F84] transition-colors hover:bg-[#E6F5FF] hover:text-[#0077CC] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
        >
          <Bell aria-hidden="true" className="size-[18px]" />
          <span
            aria-hidden="true"
            className="absolute top-2 right-2 size-2 rounded-full bg-[#C2573B] ring-2 ring-white"
          />
        </button>
        {openMenu === 'notifications' ? (
          <div className="absolute right-0 z-40 mt-2 w-72 rounded-2xl border border-[#D9E8F5] bg-[#FDFDFE] p-2 shadow-[0_18px_45px_-20px_rgba(0,153,255,0.35)]">
            <p className="px-2.5 py-2 text-xs font-semibold tracking-wide text-[#5E768A] uppercase">
              {t('admin.topbar.notifications')}
            </p>
            <ul className="space-y-0.5 text-sm">
              <li className="flex gap-2.5 rounded-xl bg-[#F4FAFE] p-2.5">
                <CheckCheck
                  aria-hidden="true"
                  className="mt-0.5 size-4 shrink-0 text-[#0077CC]"
                />
                <span className="text-[#2C4A63]">
                  {t('admin.topbar.notificationWaiting')}
                </span>
              </li>
              <li className="flex gap-2.5 rounded-xl p-2.5">
                <Bell
                  aria-hidden="true"
                  className="mt-0.5 size-4 shrink-0 text-[#9A6A17]"
                />
                <span className="text-[#2C4A63]">
                  {t('admin.topbar.notificationRenewal')}
                </span>
              </li>
            </ul>
          </div>
        ) : null}
      </div>

      <div className="relative">
        <button
          type="button"
          aria-label={t('admin.topbar.accountMenu')}
          aria-haspopup="menu"
          aria-expanded={openMenu === 'account'}
          onClick={() =>
            setOpenMenu((current) => (current === 'account' ? null : 'account'))
          }
          className="flex items-center gap-2 rounded-full p-1 pr-2 transition-colors hover:bg-[#E6F5FF] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[#0077CC]"
        >
          <span className="grid size-8 place-items-center rounded-full bg-[#0099FF] text-xs font-semibold text-[#052337]">
            {adminInitials(displayName)}
          </span>
          <span className="hidden text-left leading-tight md:block">
            <span className="block text-xs font-semibold text-[#1F3A52]">
              {displayName}
            </span>
            <span className="block text-[11px] text-[#5E768A]">
              {t('admin.roles.systemAdmin')}
            </span>
          </span>
          <ChevronDown
            aria-hidden="true"
            className="size-4 text-[#5E768A]"
          />
        </button>
        {openMenu === 'account' ? (
          <div
            role="menu"
            className="absolute right-0 z-40 mt-2 w-56 rounded-2xl border border-[#D9E8F5] bg-[#FDFDFE] p-1.5 shadow-[0_18px_45px_-20px_rgba(0,153,255,0.35)]"
          >
            <div className="px-2.5 py-2 md:hidden">
              <p className="text-sm font-semibold text-[#1F3A52]">
                {displayName}
              </p>
              <p className="text-xs text-[#5E768A]">
                {t('admin.roles.systemAdmin')}
              </p>
            </div>
            <Link
              to="/settings"
              role="menuitem"
              onClick={() => setOpenMenu(null)}
              className="flex items-center gap-2.5 rounded-xl px-2.5 py-2 text-sm text-[#2C4A63] hover:bg-[#E6F5FF]"
            >
              <UserRound aria-hidden="true" className="size-4" />
              {t('admin.topbar.profile')}
            </Link>
            <button
              type="button"
              role="menuitem"
              onClick={signOut}
              className="flex w-full items-center gap-2.5 rounded-xl px-2.5 py-2 text-left text-sm text-[#A1432D] hover:bg-[#FCF2EF]"
            >
              <LogOut aria-hidden="true" className="size-4" />
              {t('admin.topbar.signOut')}
            </button>
          </div>
        ) : null}
      </div>
    </div>
  )
}

export { AdminTopbar }
