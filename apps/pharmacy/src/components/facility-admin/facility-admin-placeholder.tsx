import { useTranslation } from '@fyda/i18n'
import { UserRoundCog } from 'lucide-react'
import { PlaceholderPage } from '../shared/placeholder-page'

export function FacilityAdminPlaceholder() {
  const { t } = useTranslation()

  return (
    <PlaceholderPage
      icon={UserRoundCog}
      title={t('pharmacy.staff.title')}
      description={t('pharmacy.staff.description')}
      heading={t('pharmacy.placeholder.heading')}
      body={t('pharmacy.placeholder.body')}
    />
  )
}
