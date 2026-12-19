import { type FormEvent, useId, useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { Input } from '@fyda/ui/components/input'
import { Loader2, Search } from 'lucide-react'
import { requestPatientAccess } from '../../api/pharmacy-api'
import { USING_MOCKS } from '../../lib/api-mode'
import { DEMO_PATIENTS } from '../../lib/pharmacy-demo-data'

const FAYDA_ID_LENGTH = USING_MOCKS ? 12 : 16
const FAYDA_ID_PATTERN = USING_MOCKS ? /^\d{12}$/ : /^\d{16}$/
const LIVE_DEMO_FAYDA_ID = '3078213602903794'

function formatFaydaId(value: string) {
  return value.replace(/(\d{4})(?=\d)/g, '$1 ').trim()
}

export function FindPatientForm() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const inputId = useId()
  const hintId = useId()
  const errorId = useId()
  const [faydaId, setFaydaId] = useState('')
  const [error, setError] = useState<string | null>(null)

  const accessMutation = useMutation({
    mutationFn: (normalizedFaydaId: string) =>
      requestPatientAccess(normalizedFaydaId),
    onSuccess: (session) => {
      setError(null)
      void navigate({
        to: '/prescriptions',
        search: { patientId: session.patient.id },
      })
    },
    onError: () => {
      setError(t('pharmacy.dashboard.findPatient.errors.failed'))
    },
  })

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const normalized = faydaId.replace(/\s+/g, '')
    if (!normalized) {
      setError(t('pharmacy.dashboard.findPatient.errors.required'))
      return
    }
    if (!FAYDA_ID_PATTERN.test(normalized)) {
      setError(
        t('pharmacy.dashboard.findPatient.errors.invalid', {
          digits: FAYDA_ID_LENGTH,
        }),
      )
      return
    }
    setError(null)
    accessMutation.mutate(normalized)
  }

  const demoFaydaId = formatFaydaId(
    USING_MOCKS ? (DEMO_PATIENTS[0]?.faydaId ?? '') : LIVE_DEMO_FAYDA_ID,
  )

  return (
    <form
      noValidate
      onSubmit={handleSubmit}
      className="rounded-2xl border border-[#ECE9FA] bg-gradient-to-br from-[#F7F6FD] via-white to-white p-5 shadow-[0_8px_24px_rgba(79,70,229,0.04)] md:p-6"
    >
      <div className="flex items-start gap-3">
        <span className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-[#5B6BF0] text-white shadow-[0_8px_18px_rgba(91,107,240,0.28)]">
          <Search className="size-5" aria-hidden="true" />
        </span>
        <div>
          <h2 className="text-lg font-semibold text-slate-900">
            {t('pharmacy.dashboard.findPatient.title')}
          </h2>
          <p className="mt-0.5 text-sm text-slate-500">
            {t('pharmacy.dashboard.findPatient.description', {
              digits: FAYDA_ID_LENGTH,
            })}
          </p>
        </div>
      </div>

      <div className="mt-5 grid gap-3 md:grid-cols-[minmax(0,1fr)_auto] md:items-start">
        <div>
          <label
            htmlFor={inputId}
            className="mb-1.5 block text-sm font-medium text-slate-700"
          >
            {t('pharmacy.dashboard.findPatient.label')}
          </label>
          <Input
            id={inputId}
            name="faydaId"
            type="text"
            inputMode="numeric"
            autoComplete="off"
            spellCheck={false}
            placeholder={'0'.repeat(FAYDA_ID_LENGTH)}
            value={faydaId}
            onChange={(event) => {
              setFaydaId(event.target.value)
              if (error) setError(null)
            }}
            aria-invalid={Boolean(error)}
            aria-describedby={error ? `${hintId} ${errorId}` : hintId}
            className="h-12 rounded-xl border-[#DCD8F5] bg-white px-3.5 text-base"
          />
          <p id={hintId} className="mt-1.5 text-xs text-slate-500">
            {t('pharmacy.dashboard.findPatient.hint', {
              faydaId: demoFaydaId,
            })}
          </p>
          {error ? (
            <p
              id={errorId}
              role="alert"
              className="mt-1.5 text-sm font-medium text-destructive"
            >
              {error}
            </p>
          ) : null}
        </div>

        <Button
          type="submit"
          disabled={accessMutation.isPending}
          className="h-12 rounded-xl px-6 text-base shadow-[0_8px_18px_rgba(91,107,240,0.28)] md:mt-[26px]"
        >
          {accessMutation.isPending ? (
            <Loader2 className="size-4 animate-spin" aria-hidden="true" />
          ) : (
            <Search className="size-4" aria-hidden="true" />
          )}
          {accessMutation.isPending
            ? t('pharmacy.dashboard.findPatient.submitting')
            : t('pharmacy.dashboard.findPatient.submit')}
        </Button>
      </div>
    </form>
  )
}
