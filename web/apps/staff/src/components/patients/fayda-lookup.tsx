import { useTranslation } from '@fyda/i18n'
import { Button } from '@fyda/ui/components/button'
import { Input } from '@fyda/ui/components/input'
import { useMutation } from '@tanstack/react-query'
import { Search } from 'lucide-react'
import { type FormEvent, type ReactNode, useState } from 'react'
import { lookupPatient, type PatientDto } from '../../lib/intake-api'

/** Finds one patient by Fayda ID. The ID is only ever sent in a request body. */
export function FaydaLookup({
  children,
}: {
  children: (patient: PatientDto) => ReactNode
}) {
  const { t } = useTranslation()
  const [faydaId, setFaydaId] = useState('')
  const lookup = useMutation({ mutationFn: lookupPatient })

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const digits = faydaId.replace(/[\s-]/g, '')
    if (digits) lookup.mutate(digits)
  }

  return (
    <div className="flex flex-col gap-4">
      <form
        onSubmit={handleSubmit}
        className="flex flex-col gap-3 rounded-2xl border bg-card p-5 shadow-sm sm:flex-row sm:items-end"
      >
        <div className="flex-1 space-y-2">
          <label htmlFor="fayda-id" className="text-sm font-medium">
            {t('patientLookup.label')}
          </label>
          <Input
            id="fayda-id"
            inputMode="numeric"
            autoComplete="off"
            value={faydaId}
            onChange={(event) => {
              setFaydaId(event.target.value)
              lookup.reset()
            }}
            className="h-10"
          />
        </div>
        <Button type="submit" className="h-10" disabled={lookup.isPending}>
          <Search aria-hidden="true" className="size-4" />
          {t('patientLookup.submit')}
        </Button>
      </form>

      {lookup.error ? (
        <p role="alert" className="text-sm text-red-700">
          {lookup.error.message}
        </p>
      ) : null}

      {lookup.data ? (
        <section
          aria-label={t('patientLookup.result')}
          className="flex flex-col gap-3 rounded-2xl border bg-card p-5 shadow-sm"
        >
          <div>
            <h2 className="text-lg font-semibold">{lookup.data.fullName}</h2>
            <p className="text-sm text-muted-foreground">
              {lookup.data.sex} · {lookup.data.dateOfBirth}
            </p>
            <p className="text-sm text-muted-foreground">
              {lookup.data.phone} · {lookup.data.region}
            </p>
          </div>
          {children(lookup.data)}
        </section>
      ) : null}
    </div>
  )
}
