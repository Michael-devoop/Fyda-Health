import { apiRequestEnvelope, type components } from '@fyda/api-client'

export type LabOrderDto = components['schemas']['LabOrderDto']
export type LabResultDto = components['schemas']['LabResultDto']

export interface LabResultInput {
  value: string
  unit: string
  refRange: string
  reportUri?: string | null
}

export function listLabOrders(signal?: AbortSignal) {
  return apiRequestEnvelope<LabOrderDto[]>('/api/v1/lab-orders', { signal })
}

export function submitLabResult(orderId: string, input: LabResultInput) {
  return apiRequestEnvelope<LabResultDto>(
    `/api/v1/lab-orders/${encodeURIComponent(orderId)}/results`,
    { method: 'POST', body: JSON.stringify(input) },
  )
}

export function correctLabResult(
  resultId: string,
  input: LabResultInput & { reason: string },
) {
  return apiRequestEnvelope<LabResultDto>(
    `/api/v1/lab-results/${encodeURIComponent(resultId)}/corrections`,
    { method: 'POST', body: JSON.stringify(input) },
  )
}
