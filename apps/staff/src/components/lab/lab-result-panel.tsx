import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { Input } from '@fyda/ui/components/input'
import {
  BellRing,
  Clock3,
  FilePlus2,
  FileText,
  LockKeyhole,
  TriangleAlert,
} from 'lucide-react'
import { type FormEvent, useState } from 'react'
import { formatCountdown, useCountdown } from '../../lib/countdown'
import {
  flagLabResult,
  getLabTest,
  type LabOrder,
  type LabResultEntryInput,
  type LabResultFlag,
  type LabResultStatus,
  parseLabResultValue,
} from '../../lib/lab-data'
import { LabReportUpload } from './lab-report-upload'

interface LabResultPanelProps {
  order: LabOrder | null
  onSave: (orderId: string, input: LabResultEntryInput) => void
  onNotify: (orderId: string) => void
  onAddCorrection: (orderId: string, input: LabResultEntryInput) => void
}

const FLAG_STYLES: Record<LabResultFlag, string> = {
  high: 'bg-red-50 text-red-800 border-red-200',
  low: 'bg-sky-50 text-sky-800 border-sky-200',
  normal: 'bg-emerald-50 text-emerald-800 border-emerald-200',
}

const FLAG_HINTS: Record<LabResultFlag, string> = {
  high: 'lab.form.flag.highHint',
  low: 'lab.form.flag.lowHint',
  normal: 'lab.form.flag.normal',
}

function FlagBadge({ flag }: { flag: LabResultFlag | null }) {
  const { t } = useTranslation()
  if (!flag) return null

  return (
    <span
      className={`inline-flex items-center gap-1 rounded-full border px-2 py-0.5 text-xs font-semibold ${FLAG_STYLES[flag]}`}
      title={t(FLAG_HINTS[flag])}
    >
      {flag === 'normal' ? null : (
        <TriangleAlert aria-hidden="true" className="size-3.5" />
      )}
      {t(`lab.form.flag.${flag}`)}
    </span>
  )
}

function EmptyResultPanel() {
  const { t } = useTranslation()

  return (
    <section
      aria-label={t('lab.form.region')}
      className="flex min-h-[260px] flex-col items-center justify-center gap-2 rounded-3xl border border-dashed border-[#B8DFFF] bg-[#FDFDFE]/95 p-6 text-center shadow-[0_12px_32px_rgba(0,153,255,0.05)]"
    >
      <FilePlus2 aria-hidden="true" className="size-7 text-slate-400" />
      <h2 id="lab-result-heading" className="text-lg font-semibold text-slate-900">
        {t('lab.form.emptyTitle')}
      </h2>
      <p className="max-w-sm text-sm text-slate-600">
        {t('lab.form.emptyDescription')}
      </p>
    </section>
  )
}

function OpenResultForm({
  order,
  onSave,
  onNotify,
}: {
  order: LabOrder
  onSave: LabResultPanelProps['onSave']
  onNotify: LabResultPanelProps['onNotify']
}) {
  const { t } = useTranslation()
  const test = getLabTest(order.testId)
  const expiresAtIso = new Date(order.accessExpiresAt).toISOString()
  const remaining = useCountdown(expiresAtIso)
  const expired = remaining <= 0
  const [value, setValue] = useState(order.result?.value ?? '')
  const [status, setStatus] = useState<LabResultStatus>(
    order.result?.status ?? 'final',
  )
  const [reportFileName, setReportFileName] = useState<string | null>(
    order.result?.reportFileName ?? null,
  )
  const [error, setError] = useState<'required' | 'invalid' | null>(null)

  const flag = flagLabResult(value, test.referenceRange)
  const notified = order.result?.notified ?? false

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (parseLabResultValue(value) === null) {
      setError(value.trim().length === 0 ? 'required' : 'invalid')
      return
    }
    setError(null)
    onSave(order.id, { value, status, reportFileName })
  }

  return (
    <section
      aria-label={t('lab.form.region')}
      className="flex min-w-0 flex-col gap-4 rounded-3xl border border-white/90 bg-[#FDFDFE]/95 p-4 shadow-[0_12px_32px_rgba(0,153,255,0.05)] sm:p-5"
    >
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div>
          <p className="text-xs font-medium tracking-[0.14em] text-[#0077CC] uppercase">
            {t('lab.form.region')}
          </p>
          <h2
            id="lab-result-heading"
            className="text-lg font-semibold text-slate-900"
          >
            {t('lab.form.heading')}
          </h2>
        </div>
        <span
          role="timer"
          className={`inline-flex items-center gap-1.5 rounded-lg px-2.5 py-1 text-sm font-semibold tabular-nums ${
            expired
              ? 'bg-red-50 text-red-800'
              : 'bg-[#E6F5FF] text-[#0066B3]'
          }`}
        >
          {expired ? (
            <LockKeyhole aria-hidden="true" className="size-4" />
          ) : (
            <Clock3 aria-hidden="true" className="size-4" />
          )}
          {t('lab.form.access', { time: formatCountdown(remaining) })}
        </span>
      </div>

      <div className="rounded-2xl border border-[#D9E8F5] bg-[#F4FAFE] p-3.5">
        <p className="text-base font-semibold text-slate-900">
          {order.firstName},{' '}
          {t('lab.list.patientMeta', {
            age: order.age,
            sex: t(`lab.sex.${order.sex.toLowerCase()}`),
          })}
        </p>
        <dl className="mt-2 grid gap-x-4 gap-y-1.5 text-sm sm:grid-cols-2">
          <div>
            <dt className="text-xs text-slate-500">
              {t('lab.form.testName')}
            </dt>
            <dd className="font-medium text-slate-900">{test.name}</dd>
          </div>
          <div>
            <dt className="text-xs text-slate-500">
              {t('lab.form.orderingDoctor')}
            </dt>
            <dd className="font-medium text-slate-900">
              {order.orderingDoctor}
            </dd>
          </div>
        </dl>
      </div>

      {expired ? (
        <p
          role="alert"
          className="rounded-xl border border-red-200 bg-red-50 px-3 py-2 text-sm font-medium text-red-900"
        >
          {t('lab.form.accessExpired')}
        </p>
      ) : null}

      <form onSubmit={handleSubmit} noValidate className="flex flex-col gap-4">
        <fieldset
          disabled={expired}
          className="flex min-w-0 flex-col gap-4 border-0 p-0"
        >
          <legend className="sr-only">{t('lab.form.heading')}</legend>

          <div className="grid gap-4 sm:grid-cols-[minmax(0,1fr)_auto]">
            <div className="flex flex-col gap-1.5">
              <label
                htmlFor="lab-result-value"
                className="text-sm font-medium text-slate-900"
              >
                {t('lab.form.resultValue')}
              </label>
              <div className="flex items-center gap-2">
                <Input
                  id="lab-result-value"
                  name="resultValue"
                  type="text"
                  inputMode="decimal"
                  autoComplete="off"
                  placeholder={t('lab.form.resultPlaceholder')}
                  value={value}
                  disabled={expired}
                  aria-invalid={error ? true : undefined}
                  aria-describedby={
                    error ? 'lab-result-value-error' : undefined
                  }
                  onChange={(event) => {
                    setValue(event.target.value)
                    if (error) setError(null)
                  }}
                  className={`h-11 flex-1 rounded-xl text-base md:text-base ${
                    error ? 'border-red-500' : 'border-slate-300'
                  }`}
                />
                <span className="rounded-lg border border-slate-200 bg-slate-50 px-2.5 py-2 text-sm font-medium whitespace-nowrap text-slate-700">
                  {test.unit}
                </span>
              </div>
              {error ? (
                <p
                  id="lab-result-value-error"
                  role="alert"
                  className="text-sm font-medium text-red-700"
                >
                  {t(
                    error === 'required'
                      ? 'lab.form.valueRequired'
                      : 'lab.form.valueInvalid',
                  )}
                </p>
              ) : null}
            </div>
            <div className="flex flex-col gap-1.5">
              <span className="text-sm font-medium text-slate-900">
                {t('lab.form.referenceRange')}
              </span>
              <span className="flex h-11 items-center rounded-xl border border-slate-200 bg-slate-50 px-3 text-sm font-medium text-slate-800">
                {test.referenceRange} {test.unit}
              </span>
            </div>
          </div>

          <div className="flex min-h-6 flex-wrap items-center gap-2" aria-live="polite">
            <FlagBadge flag={flag} />
          </div>

          <div className="grid gap-4 sm:grid-cols-2">
            <div className="flex flex-col gap-1.5">
              <label
                htmlFor="lab-result-status"
                className="text-sm font-medium text-slate-900"
              >
                {t('lab.form.status')}
              </label>
              <select
                id="lab-result-status"
                value={status}
                disabled={expired}
                onChange={(event) =>
                  setStatus(event.target.value as LabResultStatus)
                }
                className="h-11 rounded-xl border border-slate-300 bg-[#FDFDFE] px-3 text-sm text-slate-900 focus-visible:border-[#0099FF] focus-visible:ring-2 focus-visible:ring-[#0099FF]/20 focus-visible:outline-none disabled:bg-slate-100 disabled:text-slate-500"
              >
                <option value="preliminary">
                  {t('lab.form.statusPreliminary')}
                </option>
                <option value="final">{t('lab.form.statusFinal')}</option>
              </select>
            </div>
            <div className="flex flex-col gap-1">
              <span className="text-sm font-medium text-slate-900">
                {t('lab.form.reportFile')}
              </span>
              <LabReportUpload
                fileName={reportFileName}
                onChange={setReportFileName}
                disabled={expired}
              />
            </div>
          </div>

          <div className="flex flex-wrap gap-2 border-t border-slate-100 pt-1">
            <Button
              type="submit"
              disabled={expired}
              className="h-11 rounded-xl bg-[#0099FF] px-5 text-base font-semibold hover:bg-[#33ADFF]"
            >
              {t('lab.form.save')}
            </Button>
            <Button
              type="button"
              variant="outline"
              disabled={expired || !order.result || notified}
              onClick={() => onNotify(order.id)}
              className="h-11 rounded-xl border-[#8CCBFF] px-5 text-base font-semibold text-[#0066B3]"
            >
              {notified ? (
                <>
                  <BellRing aria-hidden="true" className="size-4" />
                  {t('lab.form.notified')}
                </>
              ) : (
                t('lab.form.notify')
              )}
            </Button>
          </div>
        </fieldset>
      </form>
    </section>
  )
}

function FinishedResult({
  order,
  onAddCorrection,
}: {
  order: LabOrder
  onAddCorrection: LabResultPanelProps['onAddCorrection']
}) {
  const { t } = useTranslation()
  const test = getLabTest(order.testId)
  const result = order.result
  const [correctionOpen, setCorrectionOpen] = useState(false)
  const [value, setValue] = useState('')
  const [status, setStatus] = useState<LabResultStatus>('final')
  const [reportFileName, setReportFileName] = useState<string | null>(null)
  const [error, setError] = useState<'required' | 'invalid' | null>(null)

  const resultFlag = result
    ? flagLabResult(result.value, test.referenceRange)
    : null
  const correctionFlag = correctionOpen
    ? flagLabResult(value, test.referenceRange)
    : null

  function closeCorrection() {
    setCorrectionOpen(false)
    setValue('')
    setStatus('final')
    setReportFileName(null)
    setError(null)
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (parseLabResultValue(value) === null) {
      setError(value.trim().length === 0 ? 'required' : 'invalid')
      return
    }
    onAddCorrection(order.id, { value, status, reportFileName })
    closeCorrection()
  }

  return (
    <section
      aria-label={t('lab.finished.region')}
      className="flex min-w-0 flex-col gap-4 rounded-3xl border border-white/90 bg-[#FDFDFE]/95 p-4 shadow-[0_12px_32px_rgba(0,153,255,0.05)] sm:p-5"
    >
      <div>
        <p className="text-xs font-medium tracking-[0.14em] text-emerald-700 uppercase">
          {t('lab.finished.region')}
        </p>
        <h2
          id="lab-result-heading"
          className="text-lg font-semibold text-slate-900"
        >
          {t('lab.finished.heading')}
        </h2>
      </div>

      <div className="rounded-2xl border border-[#D9E8F5] bg-[#F4FAFE] p-3.5">
        <p className="text-base font-semibold text-slate-900">
          {order.firstName},{' '}
          {t('lab.list.patientMeta', {
            age: order.age,
            sex: t(`lab.sex.${order.sex.toLowerCase()}`),
          })}
        </p>
        <dl className="mt-2 grid gap-x-4 gap-y-1.5 text-sm sm:grid-cols-2">
          <div>
            <dt className="text-xs text-slate-500">
              {t('lab.form.testName')}
            </dt>
            <dd className="font-medium text-slate-900">{test.name}</dd>
          </div>
          <div>
            <dt className="text-xs text-slate-500">
              {t('lab.form.orderingDoctor')}
            </dt>
            <dd className="font-medium text-slate-900">
              {order.orderingDoctor}
            </dd>
          </div>
        </dl>
      </div>

      <div className="flex flex-wrap items-center gap-2 rounded-2xl border border-emerald-100 bg-emerald-50/50 px-3.5 py-2.5 text-sm font-medium text-emerald-900">
        <FilePlus2 aria-hidden="true" className="size-4" />
        {t('lab.finished.originalStays')}
      </div>

      <dl className="grid gap-3 rounded-2xl border border-[#D9E8F5] bg-[#FDFDFE] p-3.5 sm:grid-cols-3">
        <div>
          <dt className="text-xs text-slate-500">
            {t('lab.finished.result')}
          </dt>
          <dd className="mt-1 flex flex-wrap items-center gap-2 text-lg font-semibold text-slate-900">
            {result?.value} {test.unit}
            <FlagBadge flag={resultFlag} />
          </dd>
        </div>
        <div>
          <dt className="text-xs text-slate-500">
            {t('lab.finished.status')}
          </dt>
          <dd className="mt-1 text-sm font-medium text-slate-800">
            {t(
              result?.status === 'preliminary'
                ? 'lab.form.statusPreliminary'
                : 'lab.form.statusFinal',
            )}
          </dd>
        </div>
        <div>
          <dt className="text-xs text-slate-500">
            {t('lab.finished.report')}
          </dt>
          <dd className="mt-1 flex items-center gap-1.5 text-sm font-medium text-slate-800">
            <FileText aria-hidden="true" className="size-4 shrink-0" />
            <span className="truncate">
              {result?.reportFileName ?? t('lab.form.noReport')}
            </span>
          </dd>
        </div>
      </dl>

      {order.corrections.length > 0 ? (
        <div className="flex flex-col gap-2">
          <h3 className="text-sm font-semibold text-slate-900">
            {t('lab.finished.correctionsHeading')}
          </h3>
          <ul className="flex flex-col gap-2">
            {order.corrections.map((correction, index) => (
              <li
                key={correction.id}
                className="rounded-xl border border-amber-200 bg-amber-50/40 p-3"
              >
                <p className="text-xs font-semibold text-amber-900">
                  {t('lab.finished.correction', { number: index + 1 })}
                </p>
                <p className="mt-1 flex flex-wrap items-center gap-2 text-base font-semibold text-slate-900">
                  {correction.value} {test.unit}
                  <FlagBadge
                    flag={flagLabResult(
                      correction.value,
                      test.referenceRange,
                    )}
                  />
                </p>
                <p className="mt-1 text-xs text-slate-600">
                  {t(
                    correction.status === 'preliminary'
                      ? 'lab.form.statusPreliminary'
                      : 'lab.form.statusFinal',
                  )}
                  {correction.reportFileName ? (
                    <>
                      {' · '}
                      {correction.reportFileName}
                    </>
                  ) : null}
                </p>
              </li>
            ))}
          </ul>
        </div>
      ) : null}

      {!correctionOpen ? (
        <div>
          <Button
            type="button"
            variant="outline"
            onClick={() => setCorrectionOpen(true)}
            className="h-11 rounded-xl border-[#8CCBFF] px-5 text-base font-semibold text-[#0066B3]"
          >
            {t('lab.finished.addCorrection')}
          </Button>
        </div>
      ) : (
        <form
          onSubmit={handleSubmit}
          noValidate
          className="flex flex-col gap-4 rounded-2xl border border-[#C9E0F2] bg-[#F4FAFE] p-4"
        >
          <h3 className="text-base font-semibold text-slate-900">
            {t('lab.finished.correctionHeading')}
          </h3>
          <div className="flex flex-col gap-1.5">
            <label
              htmlFor="lab-correction-value"
              className="text-sm font-medium text-slate-900"
            >
              {t('lab.form.resultValue')}
            </label>
            <div className="flex items-center gap-2">
              <Input
                id="lab-correction-value"
                name="correctionValue"
                type="text"
                inputMode="decimal"
                autoComplete="off"
                placeholder={t('lab.form.resultPlaceholder')}
                value={value}
                aria-invalid={error ? true : undefined}
                aria-describedby={
                  error ? 'lab-correction-value-error' : undefined
                }
                onChange={(event) => {
                  setValue(event.target.value)
                  if (error) setError(null)
                }}
                className={`h-11 flex-1 rounded-xl text-base md:text-base ${
                  error ? 'border-red-500' : 'border-slate-300'
                }`}
              />
              <span className="rounded-lg border border-slate-200 bg-[#FDFDFE] px-2.5 py-2 text-sm font-medium whitespace-nowrap text-slate-700">
                {test.unit}
              </span>
            </div>
            {error ? (
              <p
                id="lab-correction-value-error"
                role="alert"
                className="text-sm font-medium text-red-700"
              >
                {t(
                  error === 'required'
                    ? 'lab.form.valueRequired'
                    : 'lab.form.valueInvalid',
                )}
              </p>
            ) : null}
            <FlagBadge flag={correctionFlag} />
          </div>

          <div className="grid gap-4 sm:grid-cols-2">
            <div className="flex flex-col gap-1.5">
              <label
                htmlFor="lab-correction-status"
                className="text-sm font-medium text-slate-900"
              >
                {t('lab.form.status')}
              </label>
              <select
                id="lab-correction-status"
                value={status}
                onChange={(event) =>
                  setStatus(event.target.value as LabResultStatus)
                }
                className="h-11 rounded-xl border border-slate-300 bg-[#FDFDFE] px-3 text-sm text-slate-900 focus-visible:border-[#0099FF] focus-visible:ring-2 focus-visible:ring-[#0099FF]/20 focus-visible:outline-none"
              >
                <option value="preliminary">
                  {t('lab.form.statusPreliminary')}
                </option>
                <option value="final">{t('lab.form.statusFinal')}</option>
              </select>
            </div>
            <div className="flex flex-col gap-1">
              <span className="text-sm font-medium text-slate-900">
                {t('lab.form.reportFile')}
              </span>
              <LabReportUpload
                fileName={reportFileName}
                onChange={setReportFileName}
              />
            </div>
          </div>

          <div className="flex flex-wrap gap-2">
            <Button
              type="submit"
              className="h-11 rounded-xl bg-[#0099FF] px-5 text-base font-semibold hover:bg-[#33ADFF]"
            >
              {t('lab.finished.saveCorrection')}
            </Button>
            <Button
              type="button"
              variant="ghost"
              onClick={closeCorrection}
              className="h-11 rounded-xl px-5 text-base"
            >
              {t('lab.finished.cancelCorrection')}
            </Button>
          </div>
        </form>
      )}
    </section>
  )
}

export function LabResultPanel({
  order,
  onSave,
  onNotify,
  onAddCorrection,
}: LabResultPanelProps) {
  if (!order) return <EmptyResultPanel />
  if (order.status === 'completed') {
    return <FinishedResult order={order} onAddCorrection={onAddCorrection} />
  }
  return (
    <OpenResultForm order={order} onSave={onSave} onNotify={onNotify} />
  )
}
