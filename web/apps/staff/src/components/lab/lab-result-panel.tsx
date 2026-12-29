import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { Input } from '@fyda/ui/components/input'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { type FormEvent, useState } from 'react'
import {
  correctLabResult,
  type LabOrderDto,
  type LabResultDto,
  submitLabResult,
} from '../../lib/clinic-api'
import {
  downloadAttachment,
  uploadAttachment,
} from '../../lib/doctor-visit-api'
import { flagLabResult, presetForTest } from '../../lib/lab-data'
import { LabReportUpload } from './lab-report-upload'

const ATTACHMENT_PREFIX = '/api/v1/attachments/'
const CARD =
  'min-w-0 rounded-3xl border border-white bg-[#FDFDFE]/95 p-5 shadow-[0_12px_32px_rgba(0,153,255,0.05)]'

export function LabResultPanel({
  order,
  patientName,
  results,
}: {
  order: LabOrderDto | null
  patientName: string
  results: readonly LabResultDto[] | null
}) {
  const { t } = useTranslation()
  const [correcting, setCorrecting] = useState(false)

  if (!order) {
    return (
      <section aria-label={t('lab.form.region')} className={CARD}>
        <h2 className="font-semibold">{t('lab.form.emptyTitle')}</h2>
        <p className="text-sm text-slate-600">
          {t('lab.form.emptyDescription')}
        </p>
      </section>
    )
  }

  const latest = results?.find((result) => !result.isSuperseded)

  return (
    <section aria-label={t('lab.form.region')} className={CARD}>
      <h2 className="font-semibold text-slate-900">{order.test}</h2>
      <p className="text-sm text-slate-600">{patientName}</p>

      {!results ? (
        <p role="status" className="mt-4 text-sm text-slate-600">
          {t('common.loading')}
        </p>
      ) : order.status === 'Ordered' ? (
        <ResultForm order={order} />
      ) : (
        <>
          <ol className="mt-4 flex flex-col gap-3">
            {results.map((result, index) => (
              <ResultRow key={result.labId} result={result} index={index} />
            ))}
          </ol>
          <p className="mt-3 text-xs text-slate-500">
            {t('lab.finished.originalStays')}
          </p>
          {!latest ? null : correcting ? (
            <ResultForm
              order={order}
              correctionOf={latest}
              onDone={() => setCorrecting(false)}
            />
          ) : (
            <Button
              type="button"
              variant="outline"
              className="mt-3"
              onClick={() => setCorrecting(true)}
            >
              {t('lab.finished.addCorrection')}
            </Button>
          )}
        </>
      )}
    </section>
  )
}

function ResultRow({ result, index }: { result: LabResultDto; index: number }) {
  const { t } = useTranslation()
  const [failed, setFailed] = useState(false)
  const flag = flagLabResult(result.value ?? '', result.refRange ?? '')
  const attachmentId = result.reportUri?.startsWith(ATTACHMENT_PREFIX)
    ? result.reportUri.slice(ATTACHMENT_PREFIX.length)
    : null

  async function openReport(id: string) {
    setFailed(false)
    try {
      const url = URL.createObjectURL(await downloadAttachment(id))
      const link = document.createElement('a')
      link.href = url
      link.download = `lab-report-${result.labId}`
      link.click()
      URL.revokeObjectURL(url)
    } catch {
      setFailed(true)
    }
  }

  return (
    <li className="rounded-2xl border border-[#E4F0F8] p-3">
      <p className="text-xs font-semibold text-slate-500">
        {index === 0
          ? t('lab.finished.result')
          : t('lab.finished.correction', { number: index })}
        {result.recordedAt
          ? ` · ${new Date(result.recordedAt).toLocaleString()}`
          : ''}
      </p>
      <p className="text-lg font-semibold text-slate-900">
        {result.value} {result.unit}
        {flag && flag !== 'normal' ? (
          <span className="ml-2 rounded-full bg-amber-100 px-2 py-0.5 text-xs text-amber-900">
            {t(`lab.form.flag.${flag}`)}
          </span>
        ) : null}
      </p>
      <p className="text-xs text-slate-500">
        {t('lab.form.referenceRange')}: {result.refRange}
      </p>
      {result.correctionReason ? (
        <p className="text-sm text-slate-700">{result.correctionReason}</p>
      ) : null}
      {attachmentId ? (
        <Button
          type="button"
          variant="ghost"
          size="sm"
          onClick={() => void openReport(attachmentId)}
        >
          {t('lab.finished.report')}
        </Button>
      ) : null}
      {failed ? (
        <p role="alert" className="text-sm text-red-700">
          {t('lab.finished.reportError')}
        </p>
      ) : null}
    </li>
  )
}

function ResultForm({
  order,
  correctionOf,
  onDone,
}: {
  order: LabOrderDto
  correctionOf?: LabResultDto
  onDone?: () => void
}) {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const preset = presetForTest(order.test ?? '', order.testCode ?? '')
  const [value, setValue] = useState('')
  const [unit, setUnit] = useState(correctionOf?.unit ?? preset.unit)
  const [refRange, setRefRange] = useState(
    correctionOf?.refRange ?? preset.refRange,
  )
  const [reason, setReason] = useState('')
  const [file, setFile] = useState<File | null>(null)
  const [fileError, setFileError] = useState(false)
  const flag = flagLabResult(value, refRange)

  const mutation = useMutation({
    mutationFn: async () => {
      const attachment = file
        ? await uploadAttachment(order.visitId ?? '', file)
        : null
      const input = {
        value: value.trim(),
        unit: unit.trim(),
        refRange: refRange.trim(),
        reportUri: attachment
          ? `${ATTACHMENT_PREFIX}${attachment.attachmentId}`
          : (correctionOf?.reportUri ?? null),
      }
      return correctionOf
        ? correctLabResult(correctionOf.labId ?? '', {
            ...input,
            reason: reason.trim(),
          })
        : submitLabResult(order.orderId ?? '', input)
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['lab'] })
      onDone?.()
    },
  })

  const complete =
    value.trim() &&
    unit.trim() &&
    refRange.trim() &&
    (!correctionOf || reason.trim())

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (complete) mutation.mutate()
  }

  const fields = [
    ['value', 'lab.form.resultValue', value, setValue],
    ['unit', 'lab.form.unit', unit, setUnit],
    ['range', 'lab.form.referenceRange', refRange, setRefRange],
    ...(correctionOf
      ? ([['reason', 'lab.finished.reason', reason, setReason]] as const)
      : []),
  ] as const

  return (
    <form onSubmit={handleSubmit} className="mt-4 flex flex-col gap-3">
      {fields.map(([name, label, current, set]) => (
        <div key={name} className="flex flex-col gap-1.5">
          <label
            htmlFor={`lab-${name}`}
            className="text-sm font-medium text-slate-900"
          >
            {t(label)}
          </label>
          <Input
            id={`lab-${name}`}
            required
            value={current}
            onChange={(event) => set(event.target.value)}
          />
        </div>
      ))}
      {flag && flag !== 'normal' ? (
        <p className="text-sm font-semibold text-amber-800">
          {t(`lab.form.flag.${flag}Hint`)}
        </p>
      ) : null}
      <LabReportUpload
        disabled={mutation.isPending}
        onChange={(next, tooLarge) => {
          setFile(next)
          setFileError(tooLarge)
        }}
      />
      {fileError ? (
        <p role="alert" className="text-sm text-red-700">
          {t('lab.form.reportTooLarge')}
        </p>
      ) : null}
      {mutation.error ? (
        <p role="alert" className="text-sm text-red-700">
          {mutation.error.message}
        </p>
      ) : null}
      <div className="flex gap-2">
        <Button type="submit" disabled={!complete || mutation.isPending}>
          {correctionOf
            ? t('lab.finished.saveCorrection')
            : t('lab.form.save')}
        </Button>
        {onDone ? (
          <Button type="button" variant="ghost" onClick={onDone}>
            {t('lab.finished.cancelCorrection')}
          </Button>
        ) : null}
      </div>
    </form>
  )
}
