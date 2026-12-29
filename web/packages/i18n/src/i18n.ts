import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import am from './locales/am.json'
import en from './locales/en.json'

export const supportedLanguages = ['en', 'am'] as const
export type SupportedLanguage = (typeof supportedLanguages)[number]

const storageKey = 'fyda.language'

export const resources = {
  en: { translation: en },
  am: { translation: am },
} as const

function isSupportedLanguage(value: string | null): value is SupportedLanguage {
  return value !== null && supportedLanguages.includes(value as SupportedLanguage)
}

function storedLanguage(): SupportedLanguage {
  if (typeof window === 'undefined') return 'en'
  const stored = window.localStorage.getItem(storageKey)
  return isSupportedLanguage(stored) ? stored : 'en'
}

if (!i18n.isInitialized) {
  void i18n.use(initReactI18next).init({
    resources,
    lng: storedLanguage(),
    fallbackLng: 'en',
    interpolation: { escapeValue: false },
  })
}

i18n.on('languageChanged', (language) => {
  if (typeof window !== 'undefined' && isSupportedLanguage(language)) {
    window.localStorage.setItem(storageKey, language)
    document.documentElement.lang = language
  }
})

export default i18n
