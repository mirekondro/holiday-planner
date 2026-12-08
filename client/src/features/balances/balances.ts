import type { BalanceOverviewRowDto, BalanceWarningDto } from '../../api/generated/Api.ts'
import { formatDate } from '../employees/employee.ts'

/** "18.50 h" – balances are kept in hours with two decimals. */
export function formatHours(hours: number | null | undefined): string {
  return `${(hours ?? 0).toFixed(2)} h`
}

/** "2.50 d" or "–" when the employee has no working hours (days = hours / average day). */
export function formatDays(days: number | null | undefined): string {
  return days === null || days === undefined ? '–' : `${days.toFixed(2)} d`
}

/** The sentence accounting reads for a warning. */
export function describeWarning(warning: BalanceWarningDto): string {
  const hours = formatHours(Math.abs(warning.hours ?? 0))
  const on = formatDate(warning.on)
  switch (warning.kind) {
    case 'MustBeTakenSoon':
      return `${hours} of weeks 1–5 expire ${on}. Must be taken; up to 1 week can be transferred by written agreement, otherwise it is paid out.`
    case 'PayoutSoon':
      return `${hours} of the 6th week expire ${on} and are paid out unless taken or transferred.`
    case 'Debt':
      return `${hours} in debt on ${on} (max 1 week, must be 0 or more on 31 August).`
    default:
      return `${hours} – ${on}`
  }
}

export const warningLabel: Record<NonNullable<BalanceWarningDto['kind']>, string> = {
  MustBeTakenSoon: 'Must be taken soon',
  PayoutSoon: 'Paid out soon',
  Debt: 'Debt',
}

export function needsAttention(row: BalanceOverviewRowDto): boolean {
  return (row.warnings?.length ?? 0) > 0 || (row.pendingRequests ?? 0) > 0
}
