import type { EmployeeDto } from '../../api/generated/Api.ts'

const dateFormat = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium' })

export function formatDate(isoDate: string | null | undefined): string {
  if (!isoDate) return '–'
  const [year, month, day] = isoDate.split('-').map(Number)
  const date = new Date(year, month - 1, day) // local date, no time zone shift
  return Number.isNaN(date.getTime()) ? isoDate : dateFormat.format(date)
}

export function fullName(employee: EmployeeDto): string {
  return `${employee.firstName ?? ''} ${employee.lastName ?? ''}`.trim()
}

/** Still employed on the given ISO date (an end date is the last working day). */
export function isActive(employee: EmployeeDto, today: string): boolean {
  return !employee.employmentEnd || employee.employmentEnd >= today
}

/** Case-insensitive match on name or email for the list search. */
export function matchesSearch(employee: EmployeeDto, search: string): boolean {
  const needle = search.trim().toLowerCase()
  if (!needle) return true
  return `${fullName(employee)} ${employee.email ?? ''}`.toLowerCase().includes(needle)
}

export function todayIso(now = new Date()): string {
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`
}
