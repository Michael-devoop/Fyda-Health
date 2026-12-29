import { useEffect, useId, useRef, useState } from 'react'
import { useTranslation } from '@fyda/i18n'
import { AlertCircle, Bell } from 'lucide-react'
import { Button } from '@fyda/ui/components/button'

export function PharmacyNotifications() {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)
  const panelId = useId()

  useEffect(() => {
    if (!open) return

    function handlePointerDown(event: MouseEvent) {
      if (
        containerRef.current &&
        !containerRef.current.contains(event.target as Node)
      ) {
        setOpen(false)
      }
    }

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') setOpen(false)
    }

    document.addEventListener('mousedown', handlePointerDown)
    document.addEventListener('keydown', handleKeyDown)
    return () => {
      document.removeEventListener('mousedown', handlePointerDown)
      document.removeEventListener('keydown', handleKeyDown)
    }
  }, [open])

  return (
    <div ref={containerRef} className="relative">
      <Button
        type="button"
        variant="ghost"
        size="icon"
        aria-label={t('pharmacy.notifications.label')}
        aria-expanded={open}
        aria-controls={panelId}
        onClick={() => setOpen((value) => !value)}
        className="relative size-11 rounded-full"
      >
        <Bell className="size-5" aria-hidden="true" />
        <span
          aria-hidden="true"
          className="absolute top-1 right-1 flex size-5 items-center justify-center rounded-full bg-primary text-[11px] font-bold text-primary-foreground ring-2 ring-background"
        >
          2
        </span>
      </Button>

      {open ? (
        <section
          id={panelId}
          aria-label={t('pharmacy.notifications.title')}
          className="absolute top-full right-0 z-40 mt-2 w-80 max-w-[calc(100vw-2rem)] overflow-hidden rounded-2xl border border-[#ECE9FA] bg-white text-slate-900 shadow-[0_18px_48px_rgba(79,70,229,0.14)]"
        >
          <div className="border-b border-[#F0EDFA] px-4 py-3">
            <p className="font-semibold text-slate-900">{t('pharmacy.notifications.title')}</p>
            <p className="text-xs text-slate-500">
              {t('pharmacy.notifications.subtitle')}
            </p>
          </div>
          <ul className="divide-y divide-[#F0EDFA]">
            <li>
              <a
                href="/"
                onClick={() => setOpen(false)}
                className="flex gap-3 px-4 py-3 outline-none hover:bg-[#FBFAFF] focus-visible:bg-[#FBFAFF]"
              >
                <span className="mt-0.5 flex size-9 shrink-0 items-center justify-center rounded-full bg-teal-50 text-teal-800">
                  <AlertCircle className="size-4" aria-hidden="true" />
                </span>
                <span className="min-w-0">
                  <span className="block text-sm font-medium text-slate-900">
                    {t('pharmacy.notifications.consentTitle')}
                  </span>
                  <span className="block text-xs text-slate-500">
                    {t('pharmacy.notifications.consentBody')}
                  </span>
                </span>
              </a>
            </li>
            <li>
              <a
                href="/prescriptions"
                onClick={() => setOpen(false)}
                className="flex gap-3 px-4 py-3 outline-none hover:bg-[#FBFAFF] focus-visible:bg-[#FBFAFF]"
              >
                <span className="mt-0.5 flex size-9 shrink-0 items-center justify-center rounded-full bg-red-50 text-red-700">
                  <AlertCircle className="size-4" aria-hidden="true" />
                </span>
                <span className="min-w-0">
                  <span className="block text-sm font-medium text-slate-900">
                    {t('pharmacy.notifications.recallTitle')}
                  </span>
                  <span className="block text-xs text-slate-500">
                    {t('pharmacy.notifications.recallBody')}
                  </span>
                </span>
              </a>
            </li>
          </ul>
        </section>
      ) : null}
    </div>
  )
}
