import { useTranslation } from '@fyda/i18n'
import { UsersRound } from 'lucide-react'
import { PlaceholderPage } from '../components/shared/placeholder-page'

export function PatientsPage() {
  const { t } = useTranslation()

  // TODO: Move the consent capture flow here once the pharmacy patients module is implemented.
  return (
    <PlaceholderPage
      icon={UsersRound}
      title={t('pharmacy.patients.title')}
      description={t('pharmacy.patients.description')}
      heading={t('pharmacy.placeholder.heading')}
      body={t('pharmacy.placeholder.body')}
    />
  )
}
