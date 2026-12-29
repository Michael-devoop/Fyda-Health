import { type FormEvent, useId, useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { Input } from '@fyda/ui/components/input'
import { cn } from '@fyda/ui/lib/utils'
import {
  Ban,
  CheckCircle2,
  Loader2,
  PackageCheck,
  TriangleAlert,
} from 'lucide-react'
import {
  type DemoPatient,
  type DispenseResult,
  type DoseSchedule,
  type PrescriptionMedicine,
  type ActivePrescription,
  recordDispense,
} from '../../api/pharmacy-api'
import { GENERIC_ALTERNATIVES } from '../../lib/pharmacy-demo-data'
import { DispenseConfirmationDialog } from './dispense-confirmation-dialog'

interface FieldErrors {
  quantity?: string
  batch?: string
  generic?: string
  reason?: string
}

const TEXTAREA_CLASS_NAME =
  'min-h-20 w-full rounded-xl border border-[#DCD8F5] bg-white px-3 py-2 text-base text-slate-900 outline-none transition-colors placeholder:text-slate-400 focus-visible:border-[#5B6BF0] focus-visible:ring-3 focus-visible:ring-[#5B6BF0]/20 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:border-destructive aria-invalid:ring-3 aria-invalid:ring-destructive/20 md:text-sm'

export interface DispenseFormProps {
  patient: DemoPatient
  prescription: ActivePrescription
  medicine: PrescriptionMedicine
  doseSchedule: DoseSchedule
  onRecorded: (result: DispenseResult) => void
}

export function DispenseForm({
  patient,
  prescription,
  medicine,
  doseSchedule,
  onRecorded,
}: DispenseFormProps) {
  const { t } = useTranslation()
  const idPrefix = useId()
  const titleId = `${idPrefix}-title`
  const descriptionId = `${idPrefix}-description`
  const quantityId = `${idPrefix}-quantity`
  const quantityHintId = `${idPrefix}-quantity-hint`
  const quantityErrorId = `${idPrefix}-quantity-error`
  const batchId = `${idPrefix}-batch`
  const batchErrorId = `${idPrefix}-batch-error`
  const genericToggleId = `${idPrefix}-generic-toggle`
  const genericId = `${idPrefix}-generic`
  const genericHintId = `${idPrefix}-generic-hint`
  const genericErrorId = `${idPrefix}-generic-error`
  const genericListId = `${idPrefix}-generic-list`
  const reasonId = `${idPrefix}-reason`
  const reasonErrorId = `${idPrefix}-reason-error`

  const [quantity, setQuantity] = useState('')
  const [batchNumber, setBatchNumber] = useState('')
  const [substituteWithGeneric, setSubstituteWithGeneric] = useState(false)
  const [genericDrug, setGenericDrug] = useState('')
  const [substitutionReason, setSubstitutionReason] = useState('')
  const [errors, setErrors] = useState<FieldErrors>({})
  const [submitError, setSubmitError] = useState<string | null>(null)
  const [confirmOpen, setConfirmOpen] = useState(false)

  const blocked = medicine.recalled || medicine.remaining <= 0
  const medicineLabel = `${medicine.name} ${medicine.strength}`

  const dispenseMutation = useMutation({
    mutationFn: recordDispense,
    onSuccess: (result) => {
      setConfirmOpen(false)
      setSubmitError(null)
      onRecorded(result)
    },
    onError: (error) => {
      setConfirmOpen(false)
      const message =
        error instanceof Error ? error.message.toLowerCase() : ''
      const key = message.includes('recalled')
        ? 'pharmacy.dispense.errors.recalled'
        : message.includes('access') || message.includes('expired')
          ? 'pharmacy.dispense.errors.accessExpired'
          : 'pharmacy.dispense.errors.submit'
      setSubmitError(t(key))
    },
  })

  function clearFieldError(field: keyof FieldErrors) {
    setErrors((previous) => {
      if (!previous[field]) return previous
      const next = { ...previous }
      delete next[field]
      return next
    })
  }

  function validateForm(): number | null {
    const nextErrors: FieldErrors = {}
    const normalizedQuantity = quantity.trim()
    const parsedQuantity = Number(normalizedQuantity)

    if (
      !normalizedQuantity ||
      !Number.isInteger(parsedQuantity) ||
      parsedQuantity < 1 ||
      parsedQuantity > medicine.remaining
    ) {
      nextErrors.quantity = t('pharmacy.dispense.errors.quantityInvalid', {
        remaining: medicine.remaining,
      })
    }
    if (!batchNumber.trim()) {
      nextErrors.batch = t('pharmacy.dispense.errors.batchRequired')
    }
    if (substituteWithGeneric) {
      if (!genericDrug.trim()) {
        nextErrors.generic = t('pharmacy.dispense.errors.genericRequired')
      }
      if (!substitutionReason.trim()) {
        nextErrors.reason = t('pharmacy.dispense.errors.reasonRequired')
      }
    }

    setErrors(nextErrors)
    if (Object.keys(nextErrors).length > 0) return null
    return parsedQuantity
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSubmitError(null)
    if (blocked || dispenseMutation.isPending) return
    if (validateForm() === null) return
    setConfirmOpen(true)
  }

  function handleDialogCancel() {
    if (dispenseMutation.isPending) return
    setConfirmOpen(false)
  }

  function handleConfirm() {
    if (blocked || dispenseMutation.isPending) return
    const parsedQuantity = validateForm()
    if (parsedQuantity === null) {
      setConfirmOpen(false)
      return
    }

    dispenseMutation.mutate({
      patientId: patient.id,
      prescriptionId: prescription.id,
      medicineId: medicine.id,
      quantity: parsedQuantity,
      batchNumber: batchNumber.trim(),
      substituteWithGeneric,
      ...(substituteWithGeneric
        ? {
            genericDrug: genericDrug.trim(),
            substitutionReason: substitutionReason.trim(),
          }
        : {}),
      doseSchedule,
    })
  }

  return (
    <>
      <section
        aria-labelledby={titleId}
        aria-describedby={descriptionId}
        className="rounded-2xl border border-[#ECE9FA] bg-white/95 p-5 shadow-[0_8px_24px_rgba(79,70,229,0.04)] md:p-6"
      >
        <div className="flex items-start gap-3">
          <span
            aria-hidden="true"
            className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-[#EEF0FF] text-[#4452D8] ring-1 ring-[#DCD8F5]"
          >
            <PackageCheck className="size-5" />
          </span>
          <div>
            <h2 id={titleId} className="text-lg font-semibold text-slate-900">
              {t('pharmacy.dispense.formTitle', { medicine: medicineLabel })}
            </h2>
            <p
              id={descriptionId}
              className="mt-0.5 text-sm text-slate-500"
            >
              {t('pharmacy.dispense.formDescription')}
            </p>
          </div>
        </div>

        {medicine.recalled ? (
          <div
            role="alert"
            className="mt-4 flex items-start gap-2.5 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-red-950"
          >
            <Ban
              className="mt-0.5 size-5 shrink-0"
              aria-hidden="true"
            />
            <div>
              <p className="font-semibold">
                {t('pharmacy.dispense.recalled')}
              </p>
              <p className="mt-0.5 text-sm">
                {t('pharmacy.dispense.recalledDetail')}
              </p>
            </div>
          </div>
        ) : medicine.remaining <= 0 ? (
          <p
            role="status"
            className="mt-4 rounded-xl border border-[#ECE9FA] bg-[#F7F6FD] px-4 py-3 text-sm font-medium text-slate-500"
          >
            {t('pharmacy.dispense.fullyDispensed')}
          </p>
        ) : null}

        <form noValidate onSubmit={handleSubmit} className="mt-5">
          <fieldset
            disabled={blocked || dispenseMutation.isPending}
            className="min-w-0 border-0 p-0 disabled:opacity-60"
          >
            <div className="grid gap-4 sm:grid-cols-2">
              <div>
                <label
                  htmlFor={quantityId}
                  className="mb-1.5 block text-sm font-medium"
                >
                  {t('pharmacy.dispense.quantity')}
                </label>
                <Input
                  id={quantityId}
                  name="quantity"
                  type="number"
                  inputMode="numeric"
                  min={1}
                  max={Math.max(medicine.remaining, 1)}
                  step={1}
                  autoComplete="off"
                  placeholder={t('pharmacy.dispense.quantityPlaceholder')}
                  value={quantity}
                  onChange={(event) => {
                    setQuantity(event.target.value)
                    clearFieldError('quantity')
                    if (submitError) setSubmitError(null)
                  }}
                  aria-invalid={Boolean(errors.quantity)}
                  aria-describedby={
                    errors.quantity
                      ? `${quantityHintId} ${quantityErrorId}`
                      : quantityHintId
                  }
                  className="h-11 rounded-xl border-[#DCD8F5] bg-white text-base md:text-base"
                />
                <p
                  id={quantityHintId}
                  className="mt-1.5 text-xs text-slate-500"
                >
                  {t('pharmacy.dispense.quantityHint', {
                    remaining: medicine.remaining,
                  })}
                </p>
                {errors.quantity ? (
                  <p
                    id={quantityErrorId}
                    role="alert"
                    className="mt-1 text-sm font-medium text-destructive"
                  >
                    {errors.quantity}
                  </p>
                ) : null}
              </div>

              <div>
                <label
                  htmlFor={batchId}
                  className="mb-1.5 block text-sm font-medium"
                >
                  {t('pharmacy.dispense.batchNumber')}
                </label>
                <Input
                  id={batchId}
                  name="batchNumber"
                  type="text"
                  autoComplete="off"
                  placeholder={t('pharmacy.dispense.batchPlaceholder')}
                  value={batchNumber}
                  onChange={(event) => {
                    setBatchNumber(event.target.value)
                    clearFieldError('batch')
                    if (submitError) setSubmitError(null)
                  }}
                  aria-invalid={Boolean(errors.batch)}
                  aria-describedby={errors.batch ? batchErrorId : undefined}
                  className="h-11 rounded-xl border-[#DCD8F5] bg-white text-base md:text-base"
                />
                {errors.batch ? (
                  <p
                    id={batchErrorId}
                    role="alert"
                    className="mt-1 text-sm font-medium text-destructive"
                  >
                    {errors.batch}
                  </p>
                ) : null}
              </div>
            </div>

            <div className="mt-4">
              <label
                htmlFor={genericToggleId}
                className="flex min-h-11 cursor-pointer items-center justify-between gap-4 rounded-xl border border-[#ECE9FA] bg-[#FBFAFF] px-3.5 py-2.5"
              >
                <span>
                  <span className="block text-sm font-medium">
                    {t('pharmacy.dispense.genericToggle')}
                  </span>
                  <span
                    id={genericHintId}
                    className="mt-0.5 block text-xs text-slate-500"
                  >
                    {t('pharmacy.dispense.genericHint')}
                  </span>
                </span>
                <input
                  id={genericToggleId}
                  type="checkbox"
                  role="switch"
                  aria-checked={substituteWithGeneric}
                  checked={substituteWithGeneric}
                  aria-describedby={genericHintId}
                  onChange={(event) => {
                    const checked = event.target.checked
                    setSubstituteWithGeneric(checked)
                    if (!checked) {
                      setErrors((previous) => {
                        const next = { ...previous }
                        delete next.generic
                        delete next.reason
                        return next
                      })
                    }
                    if (submitError) setSubmitError(null)
                  }}
                  className="peer sr-only"
                />
                <span
                  aria-hidden="true"
                  className={cn(
                    'relative h-6 w-11 shrink-0 rounded-full transition-colors peer-focus-visible:ring-3 peer-focus-visible:ring-[#5B6BF0]/30',
                    substituteWithGeneric ? 'bg-[#5B6BF0]' : 'bg-slate-300',
                  )}
                >
                  <span
                    className={cn(
                      'absolute top-0.5 left-0.5 size-5 rounded-full bg-white shadow-sm transition-transform',
                      substituteWithGeneric && 'translate-x-5',
                    )}
                  />
                </span>
              </label>
            </div>

            {substituteWithGeneric ? (
              <div className="mt-4 grid gap-4 rounded-xl border border-dashed border-[#DCD8F5] bg-[#FBFAFF] p-4 sm:grid-cols-2">
                <div>
                  <label
                    htmlFor={genericId}
                    className="mb-1.5 block text-sm font-medium"
                  >
                    {t('pharmacy.dispense.genericSearch')}
                  </label>
                  <Input
                    id={genericId}
                    name="genericDrug"
                    type="text"
                    list={genericListId}
                    autoComplete="off"
                    placeholder={t('pharmacy.dispense.genericPlaceholder')}
                    value={genericDrug}
                    onChange={(event) => {
                      setGenericDrug(event.target.value)
                      clearFieldError('generic')
                      if (submitError) setSubmitError(null)
                    }}
                    aria-invalid={Boolean(errors.generic)}
                    aria-describedby={
                      errors.generic
                        ? `${genericHintId} ${genericErrorId}`
                        : genericHintId
                    }
                    className="h-11 rounded-xl border-[#DCD8F5] bg-white text-base md:text-base"
                  />
                  <datalist id={genericListId}>
                    {GENERIC_ALTERNATIVES.map((option) => (
                      <option key={option.id} value={option.label} />
                    ))}
                  </datalist>
                  {errors.generic ? (
                    <p
                      id={genericErrorId}
                      role="alert"
                      className="mt-1 text-sm font-medium text-destructive"
                    >
                      {errors.generic}
                    </p>
                  ) : null}
                </div>

                <div>
                  <label
                    htmlFor={reasonId}
                    className="mb-1.5 block text-sm font-medium"
                  >
                    {t('pharmacy.dispense.substitutionReason')}
                  </label>
                  <textarea
                    id={reasonId}
                    name="substitutionReason"
                    rows={2}
                    placeholder={t(
                      'pharmacy.dispense.substitutionReasonPlaceholder',
                    )}
                    value={substitutionReason}
                    onChange={(event) => {
                      setSubstitutionReason(event.target.value)
                      clearFieldError('reason')
                      if (submitError) setSubmitError(null)
                    }}
                    aria-invalid={Boolean(errors.reason)}
                    aria-describedby={
                      errors.reason ? reasonErrorId : undefined
                    }
                    className={TEXTAREA_CLASS_NAME}
                  />
                  {errors.reason ? (
                    <p
                      id={reasonErrorId}
                      role="alert"
                      className="mt-1 text-sm font-medium text-destructive"
                    >
                      {errors.reason}
                    </p>
                  ) : null}
                </div>
              </div>
            ) : null}

            {submitError ? (
              <div
                role="alert"
                className="mt-4 flex items-start gap-2.5 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-950"
              >
                <TriangleAlert
                  className="mt-0.5 size-4 shrink-0"
                  aria-hidden="true"
                />
                <p>{submitError}</p>
              </div>
            ) : null}

            <div className="mt-5 flex justify-end">
              <Button
                type="submit"
                disabled={blocked || dispenseMutation.isPending}
                className="h-11 w-full rounded-xl px-6 text-base shadow-[0_8px_18px_rgba(91,107,240,0.28)] sm:w-auto"
              >
                {dispenseMutation.isPending ? (
                  <Loader2
                    className="size-4 animate-spin"
                    aria-hidden="true"
                  />
                ) : (
                  <CheckCircle2 className="size-4" aria-hidden="true" />
                )}
                {dispenseMutation.isPending
                  ? t('pharmacy.dispense.recording')
                  : t('pharmacy.dispense.recordDispense')}
              </Button>
            </div>
          </fieldset>
        </form>
      </section>

      {confirmOpen ? (
        <DispenseConfirmationDialog
          patientName={patient.firstName}
          medicineName={medicineLabel}
          quantity={Number(quantity)}
          unit={medicine.unit}
          batchNumber={batchNumber.trim()}
          genericName={
            substituteWithGeneric ? genericDrug.trim() : undefined
          }
          substitutionReason={
            substituteWithGeneric ? substitutionReason.trim() : undefined
          }
          pending={dispenseMutation.isPending}
          onCancel={handleDialogCancel}
          onConfirm={handleConfirm}
        />
      ) : null}
    </>
  )
}
