export const PATIENT_STAGES = ['consent', 'vitals', 'doctor', 'seen'] as const

export type PatientStage = (typeof PATIENT_STAGES)[number]

export const LONG_WAIT_MINUTES = 20
export const CONSENT_ACCESS_MS = 15 * 60 * 1000

export interface VisitHistoryEntry {
  id: string
  date: string
  reason: string
  doctorName: string
  diagnosis: string
}

export interface FrontDeskPatient {
  id: string
  faydaId: string
  firstName: string
  fullName: string
  dateOfBirth: string
  sex: 'Female' | 'Male'
  phone: string
  reason: string
  stage: PatientStage
  minutesInStage: number
  otpVerified: boolean
  consentGranted: boolean
  accessExpiresAt: number | null
  doctorId: string | null
  allergies: string[]
  history: VisitHistoryEntry[]
}

export type DoctorSpecialty = 'general' | 'internal' | 'pediatrics'
export type DoctorStatus = 'available' | 'busy'

export interface FrontDeskDoctor {
  id: string
  name: string
  specialty: DoctorSpecialty
  status: DoctorStatus
}

export const DEMO_DOCTORS_ON_DUTY: readonly FrontDeskDoctor[] = [
  {
    id: 'doctor-selam',
    name: 'Dr. Selam Tesfaye',
    specialty: 'general',
    status: 'available',
  },
  {
    id: 'doctor-daniel',
    name: 'Dr. Daniel Mekonnen',
    specialty: 'internal',
    status: 'busy',
  },
  {
    id: 'doctor-ruth',
    name: 'Dr. Ruth Alemu',
    specialty: 'pediatrics',
    status: 'available',
  },
]

export const DEMO_FRONT_DESK_DEFAULT_ID = 'fd-almaz'

interface DemoPatientInput extends Omit<FrontDeskPatient, 'accessExpiresAt'> {
  accessSecondsLeft: number | null
}

function withAccess(
  patient: DemoPatientInput,
  now: number,
): FrontDeskPatient {
  const { accessSecondsLeft, ...rest } = patient
  return {
    ...rest,
    accessExpiresAt:
      accessSecondsLeft === null ? null : now + accessSecondsLeft * 1000,
  }
}

export function createDemoFrontDeskPatients(
  now = Date.now(),
): FrontDeskPatient[] {
  const demoPatients: DemoPatientInput[] = [
    {
      id: 'fd-almaz',
      faydaId: '3078213602903794',
      firstName: 'Almaz',
      fullName: 'Almaz Bekele',
      dateOfBirth: '1988-04-12',
      sex: 'Female',
      phone: '+251 91 234 5678',
      reason: 'Fever and headache',
      stage: 'vitals',
      minutesInStage: 6,
      otpVerified: true,
      consentGranted: true,
      accessSecondsLeft: 760,
      doctorId: null,
      allergies: ['Penicillin'],
      history: [
        {
          id: 'almaz-h1',
          date: '2026-10-18',
          reason: 'Fever and chills',
          doctorName: 'Dr. Selam Tesfaye',
          diagnosis: 'Malaria',
        },
        {
          id: 'almaz-h2',
          date: '2026-06-03',
          reason: 'Routine check-up',
          doctorName: 'Dr. Daniel Mekonnen',
          diagnosis: 'No acute illness',
        },
      ],
    },
    {
      id: 'fd-hirut',
      faydaId: '4211987654321098',
      firstName: 'Hirut',
      fullName: 'Hirut Alemu',
      dateOfBirth: '1992-07-15',
      sex: 'Female',
      phone: '+251 91 555 0101',
      reason: 'Headache and dizziness',
      stage: 'consent',
      minutesInStage: 24,
      otpVerified: false,
      consentGranted: false,
      accessSecondsLeft: null,
      doctorId: null,
      allergies: ['Aspirin'],
      history: [
        {
          id: 'hirut-h1',
          date: '2026-09-09',
          reason: 'Recurring headache',
          doctorName: 'Dr. Ruth Alemu',
          diagnosis: 'Migraine',
        },
      ],
    },
    {
      id: 'fd-dawit',
      faydaId: '6250724964867341',
      firstName: 'Dawit',
      fullName: 'Dawit Tesfaye',
      dateOfBirth: '1979-11-03',
      sex: 'Male',
      phone: '+251 92 876 5432',
      reason: 'Follow-up: hypertension',
      stage: 'doctor',
      minutesInStage: 12,
      otpVerified: true,
      consentGranted: true,
      accessSecondsLeft: 845,
      doctorId: 'doctor-selam',
      allergies: [],
      history: [
        {
          id: 'dawit-h1',
          date: '2026-11-20',
          reason: 'Blood pressure review',
          doctorName: 'Dr. Selam Tesfaye',
          diagnosis: 'Hypertension',
        },
        {
          id: 'dawit-h2',
          date: '2026-08-11',
          reason: 'Medication refill',
          doctorName: 'Dr. Selam Tesfaye',
          diagnosis: 'Hypertension',
        },
      ],
    },
    {
      id: 'fd-meron',
      faydaId: '3851672904418820',
      firstName: 'Meron',
      fullName: 'Meron Bekele',
      dateOfBirth: '1985-01-30',
      sex: 'Female',
      phone: '+251 91 444 7788',
      reason: 'Abdominal pain',
      stage: 'seen',
      minutesInStage: 31,
      otpVerified: true,
      consentGranted: true,
      accessSecondsLeft: 600,
      doctorId: 'doctor-selam',
      allergies: [],
      history: [
        {
          id: 'meron-h1',
          date: '2026-07-22',
          reason: 'Stomach upset',
          doctorName: 'Dr. Daniel Mekonnen',
          diagnosis: 'Gastritis',
        },
      ],
    },
    {
      id: 'fd-yonas',
      faydaId: '7720146835091246',
      firstName: 'Yonas',
      fullName: 'Yonas Alemu',
      dateOfBirth: '1974-06-25',
      sex: 'Male',
      phone: '+251 93 210 4411',
      reason: 'Diabetes review',
      stage: 'consent',
      minutesInStage: 6,
      otpVerified: true,
      consentGranted: false,
      accessSecondsLeft: null,
      doctorId: null,
      allergies: ['Sulfonamides'],
      history: [
        {
          id: 'yonas-h1',
          date: '2026-10-30',
          reason: 'Diabetes follow-up',
          doctorName: 'Dr. Daniel Mekonnen',
          diagnosis: 'Type 2 diabetes',
        },
      ],
    },
    {
      id: 'fd-selam',
      faydaId: '5398061720449315',
      firstName: 'Selam',
      fullName: 'Selam Tadesse',
      dateOfBirth: '1993-09-14',
      sex: 'Female',
      phone: '+251 94 612 3087',
      reason: 'Antenatal check',
      stage: 'doctor',
      minutesInStage: 18,
      otpVerified: true,
      consentGranted: true,
      accessSecondsLeft: 900,
      doctorId: 'doctor-selam',
      allergies: [],
      history: [],
    },
    {
      id: 'fd-hana',
      faydaId: '6041278933156824',
      firstName: 'Hana',
      fullName: 'Hana Girma',
      dateOfBirth: '1997-08-19',
      sex: 'Female',
      phone: '+251 91 908 7722',
      reason: 'Persistent cough',
      stage: 'vitals',
      minutesInStage: 21,
      otpVerified: true,
      consentGranted: true,
      accessSecondsLeft: 640,
      doctorId: null,
      allergies: [],
      history: [
        {
          id: 'hana-h1',
          date: '2026-05-14',
          reason: 'Cough and wheeze',
          doctorName: 'Dr. Ruth Alemu',
          diagnosis: 'Mild asthma',
        },
      ],
    },
    {
      id: 'fd-tigist',
      faydaId: '8463905127740631',
      firstName: 'Tigist',
      fullName: 'Tigist Alemu',
      dateOfBirth: '1989-12-02',
      sex: 'Female',
      phone: '+251 92 335 6014',
      reason: 'Chest tightness',
      stage: 'doctor',
      minutesInStage: 7,
      otpVerified: true,
      consentGranted: true,
      accessSecondsLeft: 1000,
      doctorId: 'doctor-daniel',
      allergies: [],
      history: [],
    },
    {
      id: 'fd-abel',
      faydaId: '9182736450091837',
      firstName: 'Abel',
      fullName: 'Abel Tadesse',
      dateOfBirth: '2018-03-21',
      sex: 'Male',
      phone: '+251 91 776 2390',
      reason: 'Ear pain',
      stage: 'doctor',
      minutesInStage: 5,
      otpVerified: true,
      consentGranted: true,
      accessSecondsLeft: 1100,
      doctorId: 'doctor-ruth',
      allergies: ['Amoxicillin'],
      history: [],
    },
    {
      id: 'fd-kalkidan',
      faydaId: '4829105567320184',
      firstName: 'Kalkidan',
      fullName: 'Kalkidan Tesfaye',
      dateOfBirth: '2001-05-11',
      sex: 'Female',
      phone: '+251 90 115 8842',
      reason: 'Skin rash',
      stage: 'seen',
      minutesInStage: 9,
      otpVerified: true,
      consentGranted: true,
      accessSecondsLeft: 700,
      doctorId: 'doctor-selam',
      allergies: [],
      history: [],
    },
  ]

  return demoPatients.map((patient) => withAccess(patient, now))
}

export function groupPatientsByStage(
  patients: readonly FrontDeskPatient[],
): Record<PatientStage, FrontDeskPatient[]> {
  const groups: Record<PatientStage, FrontDeskPatient[]> = {
    consent: [],
    vitals: [],
    doctor: [],
    seen: [],
  }

  for (const patient of patients) {
    groups[patient.stage].push(patient)
  }
  return groups
}

export function isWaitingTooLong(patient: FrontDeskPatient): boolean {
  return (
    patient.stage !== 'seen' && patient.minutesInStage >= LONG_WAIT_MINUTES
  )
}

export function doctorQueueCount(
  patients: readonly FrontDeskPatient[],
  doctorId: string,
): number {
  return patients.filter(
    (patient) =>
      patient.stage === 'doctor' && patient.doctorId === doctorId,
  ).length
}

export type PatientLookupResult =
  | { ok: true; patient: FrontDeskPatient }
  | { ok: false; reason: 'invalid' | 'notFound' }

const FAYDA_ID_PATTERN = /^\d{12,16}$/

export function lookupFrontDeskPatient(
  patients: readonly FrontDeskPatient[],
  rawFaydaId: string,
): PatientLookupResult {
  const faydaId = rawFaydaId.trim()
  if (!FAYDA_ID_PATTERN.test(faydaId)) {
    return { ok: false, reason: 'invalid' }
  }

  const patient = patients.find((entry) => entry.faydaId === faydaId)
  if (!patient) {
    return { ok: false, reason: 'notFound' }
  }
  return { ok: true, patient }
}

export function grantConsent(
  patients: readonly FrontDeskPatient[],
  patientId: string,
  now = Date.now(),
): FrontDeskPatient[] {
  const target = patients.find((patient) => patient.id === patientId)
  if (!target) return [...patients]

  return patients.map((patient) => {
    if (patient.id !== patientId) return patient

    const movingToVitals = patient.stage === 'consent'
    return {
      ...patient,
      otpVerified: true,
      consentGranted: true,
      accessExpiresAt: now + CONSENT_ACCESS_MS,
      stage: movingToVitals ? 'vitals' : patient.stage,
      minutesInStage: movingToVitals ? 0 : patient.minutesInStage,
    }
  })
}

export function hasActiveConsentAccess(
  patient: FrontDeskPatient,
  now = Date.now(),
): boolean {
  return (
    patient.consentGranted &&
    patient.accessExpiresAt !== null &&
    patient.accessExpiresAt > now
  )
}

export const CONSENT_STEP_KEYS = [
  'identified',
  'otpVerified',
  'consentGranted',
  'accessActive',
] as const

export type ConsentStepKey = (typeof CONSENT_STEP_KEYS)[number]
export type ConsentStepStatus =
  | 'complete'
  | 'current'
  | 'upcoming'
  | 'expired'

export interface ConsentProgressStep {
  key: ConsentStepKey
  status: ConsentStepStatus
}

export function consentProgressSteps(
  patient: FrontDeskPatient,
  options: { accessRemainingMs: number },
): ConsentProgressStep[] {
  if (patient.consentGranted) {
    return [
      { key: 'identified', status: 'complete' },
      { key: 'otpVerified', status: 'complete' },
      { key: 'consentGranted', status: 'complete' },
      {
        key: 'accessActive',
        status: options.accessRemainingMs > 0 ? 'complete' : 'expired',
      },
    ]
  }

  return [
    { key: 'identified', status: 'complete' },
    {
      key: 'otpVerified',
      status: patient.otpVerified ? 'complete' : 'current',
    },
    {
      key: 'consentGranted',
      status: patient.otpVerified ? 'current' : 'upcoming',
    },
    { key: 'accessActive', status: 'upcoming' },
  ]
}
