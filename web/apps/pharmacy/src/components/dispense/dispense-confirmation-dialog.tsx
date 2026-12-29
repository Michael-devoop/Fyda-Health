import { useEffect, useId, useRef } from 'react'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { Loader2 } from 'lucide-react'
import type { MedicineUnit } from '../../api/pharmacy-api'

const FOCUSABLE_SELECTOR = [
  'button:not([disabled])',
  '[href]',
  'input:not([disabled])',
  'select:not([disabled])',
  'textarea:not([disabled])',
  '[tabindex]:not([tabindex="-1"])',
].join(', ')

export interface DispenseConfirmationDialogProps {
  patientName: string
  medicineName: string
  quantity: number
  unit: MedicineUnit
  batchNumber: string
  genericName?: string
  substitutionReason?: string
  pending?: boolean
  onCancel: () => void
  onConfirm: () => void
}

export function DispenseConfirmationDialog({
  patientName,
  medicineName,
  quantity,
  unit,
  batchNumber,
  genericName,
  substitutionReason,
  pending = false,
  onCancel,
  onConfirm,
}: DispenseConfirmationDialogProps) {
  const { t } = useTranslation()
  const idPrefix = useId()
  const titleId = `${idPrefix}-title`
  const descriptionId = `${idPrefix}-description`
  const backdropRef = useRef<HTMLDivElement>(null)
  const dialogRef = useRef<HTMLDivElement>(null)
  const onCancelRef = useRef(onCancel)
  const pendingRef = useRef(pending)
  onCancelRef.current = onCancel
  pendingRef.current = pending

  useEffect(() => {
    const dialog = dialogRef.current
    const previouslyFocused =
      document.activeElement instanceof HTMLElement
        ? document.activeElement
        : null
    const previousOverflow = document.body.style.overflow

    document.body.style.overflow = 'hidden'
    dialog
      ?.querySelector<HTMLElement>('[data-autofocus="true"]')
      ?.focus()

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        if (!pendingRef.current) {
          event.preventDefault()
          onCancelRef.current()
        }
        return
      }

      if (event.key !== 'Tab' || !dialog) return

      const focusableElements = Array.from(
        dialog.querySelectorAll<HTMLElement>(FOCUSABLE_SELECTOR),
      ).filter((element) => element.getAttribute('aria-hidden') !== 'true')

      if (focusableElements.length === 0) {
        event.preventDefault()
        dialog.focus()
        return
      }

      const first = focusableElements[0]
      const last = focusableElements[focusableElements.length - 1]
      const activeElement = document.activeElement

      if (event.shiftKey) {
        if (activeElement === first || !dialog.contains(activeElement)) {
          event.preventDefault()
          last.focus()
        }
      } else if (activeElement === last || !dialog.contains(activeElement)) {
        event.preventDefault()
        first.focus()
      }
    }

    function handleMouseDown(event: MouseEvent) {
      if (event.target === backdropRef.current && !pendingRef.current) {
        onCancelRef.current()
      }
    }

    document.addEventListener('keydown', handleKeyDown)
    document.addEventListener('mousedown', handleMouseDown)

    return () => {
      document.removeEventListener('keydown', handleKeyDown)
      document.removeEventListener('mousedown', handleMouseDown)
      document.body.style.overflow = previousOverflow
      previouslyFocused?.focus()
    }
  }, [])

  const unitLabel =
    quantity === 1
      ? t(`pharmacy.units.${unit}.one`)
      : t(`pharmacy.units.${unit}.many`)

  return (
    <div
      ref={backdropRef}
      className="fixed inset-0 z-50 flex items-center justify-center overflow-y-auto bg-slate-950/55 p-4 backdrop-blur-[2px]"
    >
      <div
        ref={dialogRef}
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        aria-describedby={descriptionId}
        aria-busy={pending}
        tabIndex={-1}
        className="my-auto w-full max-w-lg rounded-2xl border border-[#ECE9FA] bg-white p-5 text-slate-900 shadow-[0_24px_64px_rgba(79,70,229,0.18)] outline-none md:p-6"
      >
        <h2 id={titleId} className="text-lg font-semibold text-slate-900">
          {t('pharmacy.dispense.confirm.title')}
        </h2>
        <p
          id={descriptionId}
          className="mt-1 text-sm text-slate-500"
        >
          {t('pharmacy.dispense.confirm.description')}
        </p>

        <dl className="mt-4 divide-y divide-[#F0EDFA] rounded-xl border border-[#ECE9FA] bg-[#FBFAFF] text-sm">
          <div className="flex items-start justify-between gap-4 px-4 py-2.5">
            <dt className="text-slate-500">
              {t('pharmacy.dispense.confirm.patient')}
            </dt>
            <dd className="text-right font-medium">{patientName}</dd>
          </div>
          <div className="flex items-start justify-between gap-4 px-4 py-2.5">
            <dt className="text-slate-500">
              {t('pharmacy.dispense.confirm.medicine')}
            </dt>
            <dd className="text-right font-medium">{medicineName}</dd>
          </div>
          <div className="flex items-start justify-between gap-4 px-4 py-2.5">
            <dt className="text-slate-500">
              {t('pharmacy.dispense.confirm.quantity')}
            </dt>
            <dd className="text-right font-medium tabular-nums">
              {quantity} {unitLabel}
            </dd>
          </div>
          <div className="flex items-start justify-between gap-4 px-4 py-2.5">
            <dt className="text-slate-500">
              {t('pharmacy.dispense.confirm.batch')}
            </dt>
            <dd className="text-right font-medium break-all">
              {batchNumber}
            </dd>
          </div>
          {genericName ? (
            <div className="flex items-start justify-between gap-4 px-4 py-2.5">
              <dt className="text-slate-500">
                {t('pharmacy.dispense.confirm.substitution')}
              </dt>
              <dd className="text-right font-medium">{genericName}</dd>
            </div>
          ) : null}
          {substitutionReason ? (
            <div className="px-4 py-2.5">
              <dt className="text-slate-500">
                {t('pharmacy.dispense.confirm.reason')}
              </dt>
              <dd className="mt-0.5 font-medium break-words">
                {substitutionReason}
              </dd>
            </div>
          ) : null}
        </dl>

        <div className="mt-5 flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
          <Button
            type="button"
            variant="outline"
            data-autofocus="true"
            disabled={pending}
            onClick={onCancel}
            className="h-11 rounded-xl border-[#DCD8F5] bg-white px-5"
          >
            {t('pharmacy.dispense.confirm.cancel')}
          </Button>
          <Button
            type="button"
            disabled={pending}
            onClick={onConfirm}
            className="h-11 rounded-xl px-5 shadow-[0_8px_18px_rgba(91,107,240,0.28)]"
          >
            {pending ? (
              <Loader2
                className="size-4 animate-spin"
                aria-hidden="true"
              />
            ) : null}
            {pending
              ? t('pharmacy.dispense.confirm.recording')
              : t('pharmacy.dispense.confirm.action')}
          </Button>
        </div>
      </div>
    </div>
  )
}
