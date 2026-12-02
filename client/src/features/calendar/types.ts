// Shapes the calendar works with. useCalendarData maps the API responses into these, so the grid and
// its pure helpers do not depend on the generated client (and are easy to unit test).

export type HolidayAccount = 'Weeks1to5' | 'Week6'
export type AbsenceStatus = 'Approved' | 'Pending'

export interface CalendarEmployee {
  id: string // GUID
  name: string
  employmentStart: string // ISO date
  employmentEnd: string | null // ISO date, last working day
}

export interface PlannedAbsence {
  id: string // GUID
  employeeId: string
  from: string // ISO date (YYYY-MM-DD), inclusive
  to: string // ISO date (YYYY-MM-DD), inclusive
  account: HolidayAccount
  status: AbsenceStatus
}

/** Public holiday or company day off (e.g. 24 December). Nobody works on these days. */
export interface NonWorkingDay {
  date: string // ISO date
  name: string
}
