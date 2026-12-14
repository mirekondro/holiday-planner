import type { RequestForApprovalDto, RequestType } from '../../api/generated/Api.ts'

export const typeLabel: Record<RequestType, string> = {
  Holiday: 'Holiday',
  Cancellation: 'Cancellation',
  Transfer: 'Transfer',
}

export function remainingAfter(item: RequestForApprovalDto): number {
  const hours = item.request?.hours ?? 0
  const change = item.request?.type === 'Cancellation' ? hours : -hours
  return Math.round(((item.availableHours ?? 0) + change) * 100) / 100
}
