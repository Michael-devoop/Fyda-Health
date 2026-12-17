export interface DemoPatient {
  faydaId: string
  fullName: string
  dateOfBirth: string
  sex: 'Female' | 'Male'
  phone: string
  region: string
}

export const DEMO_PATIENTS: readonly DemoPatient[] = [
  {
    faydaId: '3078213602903794',
    fullName: 'Almaz Bekele',
    dateOfBirth: '1988-04-12',
    sex: 'Female',
    phone: '+251 91 234 5678',
    region: 'Addis Ababa',
  },
  {
    faydaId: '6250724964867341',
    fullName: 'Dawit Tesfaye',
    dateOfBirth: '1979-11-03',
    sex: 'Male',
    phone: '+251 92 876 5432',
    region: 'Oromia',
  },
]

export function searchDemoPatients(query: string) {
  const normalized = query.trim().toLowerCase()
  if (!normalized) return DEMO_PATIENTS

  return DEMO_PATIENTS.filter(
    (patient) =>
      patient.faydaId.includes(normalized) ||
      patient.fullName.toLowerCase().includes(normalized),
  )
}

export function findDemoPatient(faydaId: string | null | undefined) {
  if (!faydaId) return undefined
  return DEMO_PATIENTS.find((patient) => patient.faydaId === faydaId)
}
