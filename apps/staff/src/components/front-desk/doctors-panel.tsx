import { useTranslation } from '@fyda/i18n'
import { UsersRound } from 'lucide-react'
import {
  type FrontDeskDoctor,
  type FrontDeskPatient,
  doctorQueueCount,
} from '../../lib/front-desk-data'
import { HUB_PANEL_CLASS, HubAvatarRing, initialsFor } from '../hub/hub-ui'

interface DoctorsPanelProps {
  patients: readonly FrontDeskPatient[]
  doctors: readonly FrontDeskDoctor[]
}

export function DoctorsPanel({ patients, doctors }: DoctorsPanelProps) {
  const { t } = useTranslation()

  return (
    <section
      aria-labelledby="front-desk-doctors-heading"
      className={`${HUB_PANEL_CLASS} flex min-w-0 flex-col gap-3 p-4`}
    >
      <div className="flex items-start justify-between gap-2">
        <div>
          <h2
            id="front-desk-doctors-heading"
            className="text-base font-semibold text-slate-900"
          >
            {t('frontDesk.doctors.title')}
          </h2>
          <p className="mt-0.5 text-xs text-slate-600">
            {t('frontDesk.doctors.description')}
          </p>
        </div>
        <span className="rounded-full bg-[#E6F5FF] px-2.5 py-1 text-xs font-semibold whitespace-nowrap text-[#0066B3]">
          {t('frontDesk.doctors.doctorCount', { count: doctors.length })}
        </span>
      </div>

      <ul className="flex flex-col gap-2.5">
        {doctors.map((doctor) => {
          const waiting = doctorQueueCount(patients, doctor.id)
          const available = doctor.status === 'available'

          return (
            <li
              key={doctor.id}
              className="rounded-2xl border border-[#D9E8F5] bg-[#FDFDFE] p-3 shadow-[0_6px_18px_rgba(0,153,255,0.04)]"
            >
              <div className="flex items-start gap-2.5">
                <HubAvatarRing
                  initials={initialsFor(
                    doctor.name.replace(/^Dr\.?\s*/i, ''),
                    2,
                  )}
                  progress={available ? 100 : 62}
                  tone={available ? 'teal' : 'amber'}
                  size="sm"
                />
                <div className="min-w-0">
                  <p className="font-semibold text-slate-900">{doctor.name}</p>
                  <p className="text-xs text-slate-600">
                    {t(`frontDesk.doctors.specialties.${doctor.specialty}`)}
                  </p>
                </div>
              </div>
              <div className="mt-2.5 flex flex-wrap items-center justify-between gap-2">
                <span
                  className={
                    available
                      ? 'inline-flex items-center gap-1.5 rounded-full border border-[#B8DFFF] bg-[#E6F5FF] px-2 py-0.5 text-xs font-semibold text-[#0066B3]'
                      : 'inline-flex items-center gap-1.5 rounded-full border border-amber-200 bg-amber-50 px-2 py-0.5 text-xs font-semibold text-amber-900'
                  }
                >
                  <span
                    aria-hidden="true"
                    className={
                      available
                        ? 'size-1.5 rounded-full bg-[#0099FF]'
                        : 'size-1.5 rounded-full bg-amber-500'
                    }
                  />
                  {t(`frontDesk.doctors.status.${doctor.status}`)}
                </span>
                <span className="inline-flex items-center gap-1 rounded-full bg-[#EEF8FF] px-2 py-0.5 text-xs font-medium text-slate-700">
                  <UsersRound
                    aria-hidden="true"
                    className="size-3.5 shrink-0"
                  />
                  {t('frontDesk.doctors.queueCount', { count: waiting })}
                </span>
              </div>
            </li>
          )
        })}
      </ul>
    </section>
  )
}
