import { useTranslation } from '@fyda/i18n'
import { cn } from '@fyda/ui/lib/utils'

const OPTIONS = [
  { value: 'am', label: 'አማርኛ' },
  { value: 'en', label: 'English' },
] as const

export function PharmacyLanguageToggle() {
  const { i18n, t } = useTranslation()
  const current = (i18n.resolvedLanguage ?? i18n.language ?? 'en').slice(0, 2)

  return (
    <fieldset
      aria-label={t('pharmacy.language.label')}
      className="m-0 inline-flex min-w-0 items-center rounded-full border border-[#ECE9FA] bg-white p-0.5 shadow-[0_4px_12px_rgba(79,70,229,0.06)]"
    >
      {OPTIONS.map((option) => {
        const selected = current === option.value
        return (
          <button
            key={option.value}
            type="button"
            aria-pressed={selected}
            onClick={() => void i18n.changeLanguage(option.value)}
            className={cn(
              'h-10 rounded-full px-3 text-sm font-medium transition-colors outline-none focus-visible:ring-3 focus-visible:ring-ring/50',
              selected
                ? 'bg-[#5B6BF0] text-white shadow-[0_8px_18px_rgba(91,107,240,0.28)]'
                : 'text-slate-600 hover:bg-[#F4F3FF] hover:text-[#4856D8]',
            )}
          >
            {option.label}
          </button>
        )
      })}
    </fieldset>
  )
}
