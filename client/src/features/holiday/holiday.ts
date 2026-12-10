import type { HolidayAccount, HolidayRequestError, RequestStatus } from '../../api/generated/Api.ts'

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

export function describeError(code: string): string {
    return errorText[code as HolidayRequestError] ?? code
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