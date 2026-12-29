import { useTranslation } from '@fyda/i18n'
import { PackageCheck } from 'lucide-react'
import { PlaceholderPage } from '../shared/placeholder-page'

export function DispenseQueuePlaceholder() {
  const { t } = useTranslation()

  return (
    <PlaceholderPage
      icon={PackageCheck}
      title={t('pharmacy.dispense.title')}
      description={t('pharmacy.dispense.description')}
      heading={t('pharmacy.placeholder.heading')}
      body={t('pharmacy.placeholder.body')}
    />
  )
}
