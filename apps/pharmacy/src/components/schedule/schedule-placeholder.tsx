import { useTranslation } from '@fyda/i18n'
import { CalendarDays } from 'lucide-react'
import { PlaceholderPage } from '../shared/placeholder-page'

export function SchedulePlaceholder() {
  const { t } = useTranslation()

  return (
    <PlaceholderPage
      icon={CalendarDays}
      title={t('pharmacy.schedule.title')}
      description={t('pharmacy.schedule.description')}
      heading={t('pharmacy.placeholder.heading')}
      body={t('pharmacy.placeholder.body')}
    />
  )
}
