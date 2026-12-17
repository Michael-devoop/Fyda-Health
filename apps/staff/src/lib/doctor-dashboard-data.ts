export type PatientSex = 'Female' | 'Male'

export interface VitalSummary {
  labelKey: string
  value: string
  unit?: string
  abnormal: boolean
}

export interface Medicine {
  name: string
  dose: string
  frequency: string
}

export interface LabTrend {
  name: string
  previous: string
  current: string
  direction: 'up' | 'down' | 'flat'
  abnormal: boolean
}

export interface QueuePatient {
  visitId: string
  patientId: string
  name: string
  dateOfBirth: string
  sex: PatientSex
  reason: string
  vitals: VitalSummary[]
  minutesWaiting: number
  allergies: string[]
  medicines: Medicine[]
  labTrends: LabTrend[]
  consentSecondsLeft: number
}

export interface AttentionItem {
  id: string
  kind: 'lab' | 'unsealed'
  patientName: string
  detail: string
  minutesAgo: number
}

export interface ChartPoint {
  label: string
  value: number
}

export interface DiagnosisCount {
  name: string
  count: number
}

export interface DoctorAnalytics {
  patientsSeen: ChartPoint[]
  busiestHours: ChartPoint[]
  topDiagnoses: DiagnosisCount[]
}

export interface LabResultRow {
  id: string
  patientName: string
  test: string
  result: string
  flag: 'high' | 'low' | 'normal'
  receivedMinutesAgo: number
}

export interface PrescriptionRow {
  id: string
  patientName: string
  medicine: string
  dose: string
  frequency: string
  status: 'Active' | 'Partially dispensed'
  startedDaysAgo: number
}

export function calculateAge(dateOfBirth: string, today = new Date()): number {
  const birth = new Date(`${dateOfBirth}T00:00:00Z`)
  if (Number.isNaN(birth.getTime())) return 0

  let age = today.getUTCFullYear() - birth.getUTCFullYear()
  const monthDifference = today.getUTCMonth() - birth.getUTCMonth()
  if (
    monthDifference < 0 ||
    (monthDifference === 0 && today.getUTCDate() < birth.getUTCDate())
  ) {
    age -= 1
  }
  return Math.max(0, age)
}

export function abnormalVitalCount(
  patient: Pick<QueuePatient, 'vitals'>,
): number {
  return patient.vitals.filter((vital) => vital.abnormal).length
}

export const DEMO_QUEUE: readonly QueuePatient[] = [
  {
    visitId: 'visit-4101',
    patientId: 'patient-2101',
    name: 'Almaz Bekele',
    dateOfBirth: '1990-04-12',
    sex: 'Female',
    reason: 'Fever and headache',
    vitals: [
      {
        labelKey: 'doctor.vital.bp',
        value: '158/96',
        unit: 'mmHg',
        abnormal: true,
      },
      {
        labelKey: 'doctor.vital.temp',
        value: '38.4',
        unit: '°C',
        abnormal: true,
      },
      { labelKey: 'doctor.vital.spo2', value: '94', unit: '%', abnormal: true },
      { labelKey: 'doctor.vital.pulse', value: '104', unit: 'bpm', abnormal: true },
    ],
    minutesWaiting: 8,
    allergies: ['Penicillin'],
    medicines: [
      {
        name: 'Paracetamol',
        dose: '500 mg',
        frequency: 'Every 8 hours as needed',
      },
      {
        name: 'Oral rehydration salts',
        dose: '1 sachet',
        frequency: 'After each loose stool',
      },
    ],
    labTrends: [
      {
        name: 'Haemoglobin',
        previous: '11.2 g/dL',
        current: '10.8 g/dL',
        direction: 'down',
        abnormal: true,
      },
      {
        name: 'White cell count',
        previous: '11.8 ×10⁹/L',
        current: '13.4 ×10⁹/L',
        direction: 'up',
        abnormal: true,
      },
      {
        name: 'Creatinine',
        previous: '0.9 mg/dL',
        current: '0.9 mg/dL',
        direction: 'flat',
        abnormal: false,
      },
    ],
    consentSecondsLeft: 760,
  },
  {
    visitId: 'visit-4102',
    patientId: 'patient-2102',
    name: 'Dawit Tesfaye',
    dateOfBirth: '1979-02-03',
    sex: 'Male',
    reason: 'Follow-up: hypertension',
    vitals: [
      { labelKey: 'doctor.vital.bp', value: '132/84', unit: 'mmHg', abnormal: false },
      { labelKey: 'doctor.vital.pulse', value: '78', unit: 'bpm', abnormal: false },
    ],
    minutesWaiting: 14,
    allergies: [],
    medicines: [
      { name: 'Amlodipine', dose: '5 mg', frequency: 'Once daily' },
      {
        name: 'Hydrochlorothiazide',
        dose: '25 mg',
        frequency: 'Once daily',
      },
    ],
    labTrends: [
      {
        name: 'Creatinine',
        previous: '1.0 mg/dL',
        current: '1.1 mg/dL',
        direction: 'up',
        abnormal: false,
      },
      {
        name: 'Potassium',
        previous: '4.1 mmol/L',
        current: '4.0 mmol/L',
        direction: 'flat',
        abnormal: false,
      },
    ],
    consentSecondsLeft: 845,
  },
  {
    visitId: 'visit-4103',
    patientId: 'patient-2103',
    name: 'Hana Girma',
    dateOfBirth: '1997-08-19',
    sex: 'Female',
    reason: 'Persistent cough',
    vitals: [
      { labelKey: 'doctor.vital.temp', value: '37.2', unit: '°C', abnormal: false },
      { labelKey: 'doctor.vital.spo2', value: '98', unit: '%', abnormal: false },
      { labelKey: 'doctor.vital.pulse', value: '88', unit: 'bpm', abnormal: false },
    ],
    minutesWaiting: 21,
    allergies: [],
    medicines: [
      {
        name: 'Salbutamol inhaler',
        dose: '100 mcg',
        frequency: 'Two puffs as needed',
      },
    ],
    labTrends: [
      {
        name: 'C-reactive protein',
        previous: '12 mg/L',
        current: '6 mg/L',
        direction: 'down',
        abnormal: false,
      },
    ],
    consentSecondsLeft: 640,
  },
  {
    visitId: 'visit-4104',
    patientId: 'patient-2104',
    name: 'Yonas Alemu',
    dateOfBirth: '1974-06-25',
    sex: 'Male',
    reason: 'Diabetes review',
    vitals: [
      { labelKey: 'doctor.vital.bp', value: '146/92', unit: 'mmHg', abnormal: true },
      { labelKey: 'doctor.vital.pulse', value: '96', unit: 'bpm', abnormal: true },
    ],
    minutesWaiting: 27,
    allergies: ['Sulfonamides'],
    medicines: [
      { name: 'Metformin', dose: '500 mg', frequency: 'Twice daily' },
      { name: 'Atorvastatin', dose: '20 mg', frequency: 'At night' },
    ],
    labTrends: [
      {
        name: 'HbA1c',
        previous: '8.1 %',
        current: '7.4 %',
        direction: 'down',
        abnormal: true,
      },
      {
        name: 'Creatinine',
        previous: '1.2 mg/dL',
        current: '1.2 mg/dL',
        direction: 'flat',
        abnormal: false,
      },
    ],
    consentSecondsLeft: 1020,
  },
  {
    visitId: 'visit-4105',
    patientId: 'patient-2105',
    name: 'Meron Bekele',
    dateOfBirth: '1985-01-30',
    sex: 'Female',
    reason: 'Abdominal pain',
    vitals: [
      { labelKey: 'doctor.vital.temp', value: '36.9', unit: '°C', abnormal: false },
      { labelKey: 'doctor.vital.pulse', value: '102', unit: 'bpm', abnormal: true },
    ],
    minutesWaiting: 33,
    allergies: [],
    medicines: [
      {
        name: 'Ibuprofen',
        dose: '400 mg',
        frequency: 'Every 8 hours as needed',
      },
    ],
    labTrends: [
      {
        name: 'White cell count',
        previous: '7.2 ×10⁹/L',
        current: '9.8 ×10⁹/L',
        direction: 'up',
        abnormal: false,
      },
      {
        name: 'C-reactive protein',
        previous: '3 mg/L',
        current: '18 mg/L',
        direction: 'up',
        abnormal: true,
      },
    ],
    consentSecondsLeft: 900,
  },
  {
    visitId: 'visit-4106',
    patientId: 'patient-2106',
    name: 'Selam Tadesse',
    dateOfBirth: '1993-09-14',
    sex: 'Female',
    reason: 'Antenatal check',
    vitals: [
      { labelKey: 'doctor.vital.bp', value: '118/76', unit: 'mmHg', abnormal: false },
      { labelKey: 'doctor.vital.spo2', value: '99', unit: '%', abnormal: false },
    ],
    minutesWaiting: 41,
    allergies: [],
    medicines: [
      { name: 'Folic acid', dose: '5 mg', frequency: 'Once daily' },
      { name: 'Ferrous sulfate', dose: '200 mg', frequency: 'Once daily' },
    ],
    labTrends: [
      {
        name: 'Haemoglobin',
        previous: '11.6 g/dL',
        current: '11.4 g/dL',
        direction: 'down',
        abnormal: false,
      },
      {
        name: 'Ferritin',
        previous: '42 ng/mL',
        current: '38 ng/mL',
        direction: 'down',
        abnormal: false,
      },
    ],
    consentSecondsLeft: 1200,
  },
]

export const DEMO_ATTENTION: readonly AttentionItem[] = [
  {
    id: 'attention-1',
    kind: 'lab',
    patientName: 'Almaz Bekele',
    detail: 'Malaria smear — positive',
    minutesAgo: 6,
  },
  {
    id: 'attention-2',
    kind: 'lab',
    patientName: 'Yonas Alemu',
    detail: 'HbA1c — 7.4 %',
    minutesAgo: 11,
  },
  {
    id: 'attention-3',
    kind: 'lab',
    patientName: 'Meron Bekele',
    detail: 'C-reactive protein — 18 mg/L',
    minutesAgo: 18,
  },
  {
    id: 'attention-4',
    kind: 'unsealed',
    patientName: 'Hana Girma',
    detail: 'Visit closed without a note',
    minutesAgo: 26,
  },
  {
    id: 'attention-5',
    kind: 'unsealed',
    patientName: 'Selam Tadesse',
    detail: 'Awaiting your signature',
    minutesAgo: 34,
  },
]

export const DEMO_ANALYTICS: DoctorAnalytics = {
  patientsSeen: [
    { label: '3', value: 18 },
    { label: '4', value: 22 },
    { label: '5', value: 19 },
    { label: '6', value: 26 },
    { label: '7', value: 24 },
    { label: '8', value: 21 },
    { label: '9', value: 28 },
    { label: '10', value: 30 },
    { label: '11', value: 27 },
    { label: '12', value: 25 },
    { label: '13', value: 31 },
    { label: '14', value: 29 },
    { label: '15', value: 33 },
    { label: '16', value: 35 },
  ],
  busiestHours: [
    { label: '08', value: 6 },
    { label: '09', value: 9 },
    { label: '10', value: 12 },
    { label: '11', value: 14 },
    { label: '12', value: 11 },
    { label: '13', value: 8 },
    { label: '14', value: 5 },
    { label: '15', value: 7 },
    { label: '16', value: 10 },
    { label: '17', value: 8 },
  ],
  topDiagnoses: [
    { name: 'Malaria', count: 18 },
    { name: 'Upper respiratory infection', count: 14 },
    { name: 'Hypertension', count: 11 },
    { name: 'Gastroenteritis', count: 9 },
    { name: 'Type 2 diabetes', count: 7 },
  ],
}

export const DEMO_LAB_RESULTS: readonly LabResultRow[] = [
  {
    id: 'lab-9001',
    patientName: 'Almaz Bekele',
    test: 'Malaria smear',
    result: 'Positive (P. falciparum)',
    flag: 'high',
    receivedMinutesAgo: 6,
  },
  {
    id: 'lab-9002',
    patientName: 'Yonas Alemu',
    test: 'HbA1c',
    result: '7.4 %',
    flag: 'high',
    receivedMinutesAgo: 11,
  },
  {
    id: 'lab-9003',
    patientName: 'Meron Bekele',
    test: 'C-reactive protein',
    result: '18 mg/L',
    flag: 'high',
    receivedMinutesAgo: 18,
  },
]

export const DEMO_PRESCRIPTIONS: readonly PrescriptionRow[] = [
  {
    id: 'rx-7001',
    patientName: 'Dawit Tesfaye',
    medicine: 'Amlodipine',
    dose: '5 mg',
    frequency: 'Once daily',
    status: 'Active',
    startedDaysAgo: 21,
  },
  {
    id: 'rx-7002',
    patientName: 'Yonas Alemu',
    medicine: 'Metformin',
    dose: '500 mg',
    frequency: 'Twice daily',
    status: 'Active',
    startedDaysAgo: 46,
  },
  {
    id: 'rx-7003',
    patientName: 'Selam Tadesse',
    medicine: 'Ferrous sulfate',
    dose: '200 mg',
    frequency: 'Once daily',
    status: 'Partially dispensed',
    startedDaysAgo: 9,
  },
  {
    id: 'rx-7004',
    patientName: 'Hana Girma',
    medicine: 'Salbutamol inhaler',
    dose: '100 mcg',
    frequency: 'Two puffs as needed',
    status: 'Active',
    startedDaysAgo: 3,
  },
]

export const DEMO_DASHBOARD_STATS = {
  waiting: DEMO_QUEUE.length,
  inConsultation: 1,
  labResultsReady: DEMO_LAB_RESULTS.length,
  sealedToday: 9,
} as const

export function findQueuePatient(patientId: string | null) {
  if (!patientId) return null
  return DEMO_QUEUE.find((patient) => patient.patientId === patientId) ?? null
}
