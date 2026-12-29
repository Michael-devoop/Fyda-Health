import { useTranslation } from 'react-i18next'
import { supportedLanguages, type SupportedLanguage } from './i18n'

export interface LanguageSwitcherProps {
  className?: string
}

export function LanguageSwitcher({ className }: LanguageSwitcherProps) {
  const { i18n, t } = useTranslation()
  const current = (i18n.resolvedLanguage ?? 'en') as SupportedLanguage

  return (
    <label className={className}>
      <span className="sr-only">{t('language.label')}</span>
      <select
        value={current}
        onChange={(event) => void i18n.changeLanguage(event.target.value)}
        className="rounded-md border border-input bg-background px-2 py-1 text-sm"
      >
        {supportedLanguages.map((language) => (
          <option key={language} value={language}>
            {t(`language.${language}`)}
          </option>
        ))}
      </select>
    </label>
  )
}
