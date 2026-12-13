import type { RequestForApprovalDto, RequestType } from '../../api/generated/Api.ts'

export const typeLabel: Record<RequestType, string> = {
  Holiday: 'Holiday',
  Cancellation: 'Cancellation',
  Transfer: 'Transfer',
}

export function remainingAfter(item: RequestForApprovalDto): number {
  return Math.round(((item.availableHours ?? 0) - (item.request?.hours ?? 0)) * 100) / 100
}
