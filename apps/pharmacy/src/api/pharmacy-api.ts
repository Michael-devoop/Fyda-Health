export interface PharmacyDashboardSummary {
  facilityName: string
  pendingPrescriptions: number
  readyToDispense: number
  lowStockItems: number
}

export interface PharmacyApiEnvelope<T> {
  success: true
  data: T
}

async function getJson<T>(path: string): Promise<PharmacyApiEnvelope<T>> {
  const response = await fetch(path)
  const payload = (await response.json().catch(() => null)) as
    | PharmacyApiEnvelope<T>
    | { title?: string; detail?: string }
    | null

  if (!response.ok) {
    const problem = payload as { title?: string; detail?: string } | null
    throw new Error(
      problem?.detail ??
        problem?.title ??
        `The request failed with status ${response.status}.`,
    )
  }

  return payload as PharmacyApiEnvelope<T>
}

export async function fetchPharmacyDashboard() {
  return (await getJson<PharmacyDashboardSummary>('/api/v1/pharmacy/dashboard'))
    .data
}
