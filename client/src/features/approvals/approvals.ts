import type { RequestForApprovalDto, RequestType } from '../../api/generated/Api.ts'

export const typeLabel: Record<RequestType, string> = {
  Holiday: 'Holiday',
  Cancellation: 'Cancellation',
  Transfer: 'Transfer',
}

export function remainingAfter(item: RequestForApprovalDto): number {
  const hours = item.request?.hours ?? 0
  const type = item.request?.type
  const change = type === 'Cancellation' ? hours : type === 'Transfer' ? 0 : -hours
  return Math.round(((item.availableHours ?? 0) + change) * 100) / 100
}
