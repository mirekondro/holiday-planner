import type { SettlementItemDto, SettlementKind, SettlementReason } from '../../api/generated/Api.ts'

export const kindLabel: Record<SettlementKind, string> = {
  Payout: 'Flag for payout',
  HolidayFund: 'Report to the holiday fund',
}

export const reasonLabel: Record<SettlementReason, string> = {
  Expired: 'Usage period ended',
  Leaving: 'Employment ended',
}

export function totalHours(items: SettlementItemDto[], kind: SettlementKind): number {
  return Math.round(items.filter((i) => i.kind === kind).reduce((sum, i) => sum + (i.hours ?? 0), 0) * 100) / 100
}
