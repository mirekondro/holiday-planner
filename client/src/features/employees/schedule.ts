import type { ScheduleDayDto } from '../../api/generated/Api.ts'

/** One row of the schedule editor. Times are "HH:mm" as given by <input type="time">. */
export interface WeekRow {
  weekday: number // 1 = Monday … 5 = Friday
  working: boolean
  start: string
  end: string
}

export const weekdayNames = ['', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday']

/** Business Esbjerg full time: Mon–Thu 7.5 h, Fri 7 h = 37 h. */
export function fullTimeWeek(): WeekRow[] {
  return [1, 2, 3, 4, 5].map((weekday) => ({
    weekday,
    working: true,
    start: '08:00',
    end: weekday === 5 ? '15:00' : '15:30',
  }))
}

function minutes(time: string): number | null {
  const match = time.match(/^(\d{2}):(\d{2})$/)
  if (!match) return null
  return Number(match[1]) * 60 + Number(match[2])
}

/** Hours for one row, 0 for a day off or invalid times. Shown live while editing. */
export function rowHours(row: WeekRow): number {
  if (!row.working) return 0
  const start = minutes(row.start)
  const end = minutes(row.end)
  if (start === null || end === null || end <= start) return 0
  return (end - start) / 60
}

export function weeklyHours(rows: WeekRow[]): number {
  return Math.round(rows.reduce((sum, row) => sum + rowHours(row), 0) * 100) / 100
}

/** Quick check before sending. The server validates the same rules (WorkScheduleRules). */
export function weekProblems(rows: WeekRow[]): string[] {
  const problems: string[] = []
  for (const row of rows) {
    if (!row.working) continue
    if (minutes(row.start) === null || minutes(row.end) === null)
      problems.push(`${weekdayNames[row.weekday]}: give both From and To.`)
    else if (rowHours(row) === 0) problems.push(`${weekdayNames[row.weekday]}: To must be later than From.`)
  }
  if (rows.every((row) => !row.working)) problems.push('A schedule needs at least one working day.')
  return problems
}

export function toScheduleDays(rows: WeekRow[]): ScheduleDayDto[] {
  return rows.map((row) => ({
    weekday: row.weekday,
    start: row.working ? row.start : null,
    end: row.working ? row.end : null,
  }))
}

export function fromScheduleDays(days: ScheduleDayDto[] | undefined): WeekRow[] {
  return fullTimeWeek().map((fallback) => {
    const day = days?.find((d) => d.weekday === fallback.weekday)
    if (!day) return fallback
    return day.start && day.end
      ? { weekday: fallback.weekday, working: true, start: day.start, end: day.end }
      : { ...fallback, working: false }
  })
}

/** "08:00–15:30" or "Day off". */
export function describeDay(day: ScheduleDayDto): string {
  return day.start && day.end ? `${day.start}–${day.end}` : 'Day off'
}
