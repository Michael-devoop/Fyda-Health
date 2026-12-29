import { useTranslation } from '@fyda/i18n'
import { useId } from 'react'

const MAX_BYTES = 10 * 1024 * 1024

export function LabReportUpload({
  onChange,
  disabled = false,
}: {
  onChange: (file: File | null, tooLarge: boolean) => void
  disabled?: boolean
}) {
  const { t } = useTranslation()
  const id = useId()

  return (
    <div className="flex flex-col gap-1.5">
      <label htmlFor={id} className="text-sm font-medium text-slate-900">
        {t('lab.form.reportInput')}
      </label>
      <input
        id={id}
        type="file"
        accept=".pdf,image/*"
        disabled={disabled}
        aria-describedby={`${id}-hint`}
        onChange={(event) => {
          const file = event.target.files?.[0] ?? null
          const tooLarge = !!file && file.size > MAX_BYTES
          onChange(tooLarge ? null : file, tooLarge)
        }}
        className="rounded-xl border border-dashed border-[#B8DFFF] bg-[#F8FCFF] p-3 text-sm file:mr-3 file:rounded-full file:border-0 file:bg-[#E6F5FF] file:px-3 file:py-1.5 file:font-semibold file:text-[#0066B3]"
      />
      <p id={`${id}-hint`} className="text-xs text-slate-500">
        {t('lab.form.reportHint')}
      </p>
    </div>
  )
}
