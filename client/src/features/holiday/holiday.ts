import type { HolidayAccount, HolidayRequestDto, HolidayRequestError, RequestStatus } from '../../api/generated/Api.ts'

export const accountLabel: Record<HolidayAccount, string> = {
  Weeks1to5: 'Weeks 1–5',
  Week6: '6th week',
}

export const statusLabel: Record<RequestStatus, string> = {
  Pending: 'Waiting for approval',
  Approved: 'Approved',
  Declined: 'Declined',
  Withdrawn: 'Withdrawn',
}

const errorText: Record<HolidayRequestError, string> = {
  EndBeforeStart: 'The last day is before the first day.',
  NoWorkingDays: 'There are no working days in this period.',
  TooShortNotice: 'Too short notice: main holiday needs 3 months, other holiday 1 month.',
  MainHolidayOutsideWindow: 'Main holiday must be between 1 May and 30 September.',
  InsufficientBalance: 'You do not have enough holiday for this.',
  ExceedsHolidayDebt: 'This would take you more than one week into holiday debt.',
  NegativeOnAugust31: 'Your balance would be negative on 31 August.',
}

const otherErrorText: Record<string, string> = {
  NotAnApprovedHoliday: 'Only approved holiday can be cancelled.',
  AlreadyStarted: 'The holiday has already started and can no longer be cancelled.',
  AlreadyCancelled: 'This holiday is already cancelled.',
  AlreadyRequested: 'A cancellation of this holiday is already waiting for approval.',
  NothingToTransfer: 'There is no holiday that can be transferred right now.',
  NotPositive: 'Enter more than 0 hours.',
  MoreThanOneWeek: 'At most one week per holiday year can be transferred (earlier transfers count too).',
  MoreThanBalance: 'You do not have that many hours left in the year that expires next.',
}

export function describeError(code: string): string {
  return errorText[code as HolidayRequestError] ?? otherErrorText[code] ?? code
}

export function formatHours(hours: number | undefined): string {
  return `${(hours ?? 0).toFixed(2)} h`
}

export function toDays(hours: number | undefined, weeklyHours: number | undefined): number {
  if (!weeklyHours) return 0
  return Math.round(((hours ?? 0) / (weeklyHours / 5)) * 10) / 10
}

export function formatBalance(hours: number | undefined, weeklyHours: number | undefined): string {
  if (!weeklyHours) return formatHours(hours)
  return `${formatHours(hours)} (${toDays(hours, weeklyHours)} days)`
}

export function earningYearLabel(account: HolidayAccount | undefined, year: number | null | undefined): string {
  if (year == null) return ''
  return account === 'Week6' ? `${year}` : `${year}/${year + 1}`
}

export function cancellationOf(holiday: HolidayRequestDto, all: HolidayRequestDto[]): HolidayRequestDto | undefined {
  return all.find(
    (r) =>
      r.type === 'Cancellation' &&
      r.relatedRequestId === holiday.id &&
      (r.status === 'Approved' || r.status === 'Pending'),
  )
}

export function canCancel(holiday: HolidayRequestDto, all: HolidayRequestDto[], today: string): boolean {
  return (
    holiday.type === 'Holiday' &&
    holiday.status === 'Approved' &&
    !!holiday.from &&
    holiday.from > today &&
    !cancellationOf(holiday, all)
  )
}
