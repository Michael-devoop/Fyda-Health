import { useTranslation } from '@fyda/i18n'
import { FileText, UploadCloud, X } from 'lucide-react'
import { type DragEvent, useId, useRef, useState } from 'react'

interface LabReportUploadProps {
  fileName: string | null
  onChange: (fileName: string | null) => void
  disabled?: boolean
}

export function LabReportUpload({
  fileName,
  onChange,
  disabled = false,
}: LabReportUploadProps) {
  const { t } = useTranslation()
  const inputId = useId()
  const hintId = useId()
  const inputRef = useRef<HTMLInputElement>(null)
  const [dragging, setDragging] = useState(false)

  function handleDragOver(event: DragEvent<HTMLLabelElement>) {
    event.preventDefault()
    if (!disabled) setDragging(true)
  }

  function handleDragLeave(event: DragEvent<HTMLLabelElement>) {
    event.preventDefault()
    setDragging(false)
  }

  function handleDrop(event: DragEvent<HTMLLabelElement>) {
    event.preventDefault()
    setDragging(false)
    if (disabled) return
    const file = event.dataTransfer.files[0]
    if (file) onChange(file.name)
  }

  function clearFile() {
    onChange(null)
    if (inputRef.current) inputRef.current.value = ''
  }

  return (
    <div className="flex flex-col gap-2">
      <label
        htmlFor={inputId}
        className="text-sm font-medium text-slate-900"
      >
        {t('lab.form.reportInput')}
      </label>
      <input
        ref={inputRef}
        id={inputId}
        type="file"
        accept=".pdf,image/*"
        disabled={disabled}
        aria-describedby={hintId}
        className="sr-only"
        onChange={(event) => {
          const file = event.target.files?.[0]
          if (file) onChange(file.name)
        }}
      />
      <label
        htmlFor={inputId}
        onDragOver={handleDragOver}
        onDragLeave={handleDragLeave}
        onDrop={handleDrop}
        className={`flex cursor-pointer flex-col items-center justify-center gap-1.5 rounded-xl border border-dashed px-4 py-5 text-center transition-colors focus-within:ring-2 focus-within:ring-[#0099FF]/30 ${
          disabled
            ? 'cursor-not-allowed border-slate-200 bg-slate-50 text-slate-400'
            : dragging
              ? 'border-[#0099FF] bg-[#E6F5FF] text-[#052337]'
              : 'border-slate-300 bg-slate-50/60 text-slate-700 hover:border-[#0099FF] hover:bg-[#E6F5FF]/40'
        }`}
      >
        <UploadCloud aria-hidden="true" className="size-5" />
        <span className="text-sm font-medium">
          {dragging ? t('lab.form.reportDropActive') : t('lab.form.reportDrop')}
        </span>
        <span id={hintId} className="text-xs text-slate-500">
          {t('lab.form.reportHint')}
        </span>
      </label>
      {fileName ? (
        <div className="flex items-center justify-between gap-2 rounded-lg border border-[#B8DFFF] bg-[#E6F5FF]/60 px-3 py-2">
          <span className="flex min-w-0 items-center gap-2 text-sm text-[#052337]">
            <FileText aria-hidden="true" className="size-4 shrink-0" />
            <span className="truncate">
              {t('lab.form.reportSelected', { name: fileName })}
            </span>
          </span>
          <button
            type="button"
            onClick={clearFile}
            disabled={disabled}
            aria-label={t('lab.form.removeReport')}
            className="inline-flex size-7 shrink-0 items-center justify-center rounded-md text-[#0066B3] hover:bg-[#D9EEFF] focus-visible:ring-2 focus-visible:ring-[#0099FF] focus-visible:outline-none disabled:pointer-events-none disabled:opacity-40"
          >
            <X aria-hidden="true" className="size-4" />
          </button>
        </div>
      ) : (
        <p className="text-xs text-slate-500">{t('lab.form.noReport')}</p>
      )}
    </div>
  )
}
