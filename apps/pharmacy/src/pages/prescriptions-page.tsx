import { useTranslation } from '@fyda/i18n'
import { Pill } from 'lucide-react'
import { PlaceholderPage } from '../components/shared/placeholder-page'

export function PrescriptionsPage() {
  const { t } = useTranslation()

  return (
    <PlaceholderPage
      icon={Pill}
      title={t('pharmacy.prescriptions.title')}
      description={t('pharmacy.prescriptions.description')}
      heading={t('pharmacy.placeholder.heading')}
      body={t('pharmacy.placeholder.body')}
    />
  )
}
