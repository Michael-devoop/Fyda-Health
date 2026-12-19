import type {
  ActivePrescription,
  DashboardCounts,
  DemoPatient,
  MedicineUnit,
  PatientPrescriptions,
  TodayDispense,
} from '../api/pharmacy-api'

export const DASHBOARD_COUNTS: DashboardCounts = {
  dispensedToday: 24,
  partlyDispensed: 5,
  consentRequestsWaiting: 2,
  substitutionsToday: 3,
}

export const TODAY_DISPENSES: TodayDispense[] = [
  {
    id: 'disp-001',
    time: '09:42',
    patientFirstName: 'Hanna',
    medicineName: 'Amoxicillin',
    medicineStrength: '500 mg',
    quantity: 9,
    unit: 'tablet',
    pharmacistName: 'Dawit Bekele',
    status: 'Dispensed',
  },
  {
    id: 'disp-002',
    time: '09:25',
    patientFirstName: 'Tesfaye',
    medicineName: 'Metformin',
    medicineStrength: '500 mg',
    quantity: 30,
    unit: 'tablet',
    pharmacistName: 'Selamawit Girma',
    status: 'Dispensed',
  },
  {
    id: 'disp-003',
    time: '09:10',
    patientFirstName: 'Meron',
    medicineName: 'Salbutamol',
    medicineStrength: '100 mcg',
    quantity: 1,
    unit: 'inhaler',
    pharmacistName: 'Dawit Bekele',
    status: 'Partly dispensed',
  },
  {
    id: 'disp-004',
    time: '08:54',
    patientFirstName: 'Bereket',
    medicineName: 'Omeprazole',
    medicineStrength: '20 mg',
    quantity: 14,
    unit: 'capsule',
    pharmacistName: 'Selamawit Girma',
    status: 'Dispensed',
  },
  {
    id: 'disp-005',
    time: '08:31',
    patientFirstName: 'Rahel',
    medicineName: 'Paracetamol',
    medicineStrength: '500 mg',
    quantity: 10,
    unit: 'tablet',
    pharmacistName: 'Dawit Bekele',
    status: 'Dispensed',
  },
  {
    id: 'disp-006',
    time: '08:12',
    patientFirstName: 'Yonas',
    medicineName: 'Ceftriaxone',
    medicineStrength: '1 g',
    quantity: 1,
    unit: 'vial',
    pharmacistName: 'Selamawit Girma',
    status: 'Dispensed',
  },
]

export const DEMO_PATIENTS: DemoPatient[] = [
  {
    id: 'patient-hanna',
    faydaId: '000012345678',
    firstName: 'Hanna',
    age: 34,
    sex: 'Female',
    allergies: ['Penicillin'],
  },
  {
    id: 'patient-tesfaye',
    faydaId: '000098765432',
    firstName: 'Tesfaye',
    age: 58,
    sex: 'Male',
    allergies: ['Sulfa drugs'],
  },
  {
    id: 'patient-meron',
    faydaId: '000011223344',
    firstName: 'Meron',
    age: 27,
    sex: 'Female',
    allergies: [],
  },
]

const DEMO_PRESCRIPTIONS: Record<string, ActivePrescription[]> = {
  'patient-hanna': [
    {
      id: 'rx-001',
      prescriberName: 'Dr. Alemu Bekele',
      facilityName: 'Fyda Health Central',
      prescribedDate: '2026-12-14',
      status: 'Partially dispensed',
      doctorInstructions:
        'Take as directed for 7 days. Complete the full course even if symptoms improve. Return if fever persists beyond 3 days.',
      medicines: [
        {
          id: 'med-001',
          name: 'Amoxicillin',
          strength: '500 mg',
          unit: 'tablet',
          prescribed: 15,
          dispensed: 6,
          remaining: 9,
          recalled: false,
        },
        {
          id: 'med-002',
          name: 'Azithromycin',
          strength: '250 mg',
          unit: 'tablet',
          prescribed: 6,
          dispensed: 0,
          remaining: 6,
          recalled: false,
        },
      ],
    },
    {
      id: 'rx-002',
      prescriberName: 'Dr. Selam Tesfaye',
      facilityName: 'Fyda Health Central',
      prescribedDate: '2026-12-16',
      status: 'Open',
      doctorInstructions:
        'Take with plenty of water. Avoid direct sunlight during treatment. Return if rash or breathing difficulty develops.',
      medicines: [
        {
          id: 'med-003',
          name: 'Co-trimoxazole',
          strength: '480 mg',
          unit: 'tablet',
          prescribed: 20,
          dispensed: 0,
          remaining: 20,
          recalled: true,
        },
        {
          id: 'med-004',
          name: 'Paracetamol',
          strength: '500 mg',
          unit: 'tablet',
          prescribed: 10,
          dispensed: 0,
          remaining: 10,
          recalled: false,
        },
      ],
    },
  ],
  'patient-tesfaye': [
    {
      id: 'rx-003',
      prescriberName: 'Dr. Hana Girma',
      facilityName: 'Fyda Health Central',
      prescribedDate: '2026-12-13',
      status: 'Partially dispensed',
      doctorInstructions:
        'Take with meals. Check blood sugar regularly and report dizziness or unusual tiredness.',
      medicines: [
        {
          id: 'med-005',
          name: 'Metformin',
          strength: '500 mg',
          unit: 'tablet',
          prescribed: 60,
          dispensed: 30,
          remaining: 30,
          recalled: false,
        },
        {
          id: 'med-006',
          name: 'Atorvastatin',
          strength: '20 mg',
          unit: 'tablet',
          prescribed: 30,
          dispensed: 0,
          remaining: 30,
          recalled: false,
        },
      ],
    },
  ],
  'patient-meron': [
    {
      id: 'rx-004',
      prescriberName: 'Dr. Yared Assefa',
      facilityName: 'Fyda Health Central',
      prescribedDate: '2026-12-16',
      status: 'Open',
      doctorInstructions:
        'Use 1 inhalation when needed for wheezing. Seek urgent care if breathing does not improve.',
      medicines: [
        {
          id: 'med-007',
          name: 'Salbutamol',
          strength: '100 mcg',
          unit: 'inhaler',
          prescribed: 1,
          dispensed: 0,
          remaining: 1,
          recalled: false,
        },
      ],
    },
  ],
}

export const GENERIC_ALTERNATIVES: { id: string; label: string }[] = [
  { id: 'generic-amoxicillin', label: 'Amoxicillin (generic) 250 mg' },
  { id: 'generic-ibuprofen', label: 'Ibuprofen (generic) 200 mg' },
  { id: 'generic-metformin', label: 'Metformin (generic) 500 mg' },
  { id: 'generic-paracetamol', label: 'Paracetamol (generic) 500 mg' },
  { id: 'generic-warfarin', label: 'Warfarin (generic) 5 mg' },
]

export const MEDICINE_UNITS: readonly MedicineUnit[] = [
  'tablet',
  'capsule',
  'inhaler',
  'sachet',
  'vial',
  'bottle',
]

export function demoFaydaIdForPatient(patient: DemoPatient) {
  return patient.faydaId
}

export function getDemoPatientByFaydaId(faydaId: string) {
  const normalized = faydaId.replace(/\s+/g, '')
  return DEMO_PATIENTS.find((patient) => patient.faydaId === normalized)
}

export function getDemoPatientById(patientId: string) {
  return DEMO_PATIENTS.find((patient) => patient.id === patientId)
}

export function createDemoPrescriptions(): Record<string, ActivePrescription[]> {
  return Object.fromEntries(
    Object.entries(DEMO_PRESCRIPTIONS).map(([patientId, prescriptions]) => [
      patientId,
      prescriptions.map((prescription) => ({
        ...prescription,
        medicines: prescription.medicines.map((medicine) => ({ ...medicine })),
      })),
    ]),
  )
}

export type DemoPatientPrescriptions = PatientPrescriptions
