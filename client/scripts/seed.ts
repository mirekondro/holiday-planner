/**
 * Demo data for development, testing and the exam demo.
 *
 * Goes through the real API (not straight into the database), so every business rule – validation,
 * holiday balance, notice periods, approval – is applied exactly as for a real user, and the ledger
 * stays consistent.
 *
 *   PowerShell:  $env:SEED_OWNER_PASSWORD="<owner password>"; npm run seed
 *   bash:        SEED_OWNER_PASSWORD=... npm run seed
 *
 * Optional: SEED_API_URL (default http://localhost:5102), SEED_OWNER_EMAIL (default owner@businessesbjerg.com),
 * SEED_PASSWORD (password given to all demo logins). Seeding a non-local API needs SEED_ALLOW_REMOTE=yes.
 * Running it twice is safe: it stops if the demo employees already exist.
 */
import { Api, type HolidayAccount, type ScheduleDayDto } from '../src/api/generated/Api.ts'

const apiUrl = (process.env.SEED_API_URL ?? 'http://localhost:5102').replace(/\/$/, '')
const ownerEmail = process.env.SEED_OWNER_EMAIL ?? 'owner@businessesbjerg.com'
const ownerPassword = process.env.SEED_OWNER_PASSWORD
const demoPassword = process.env.SEED_PASSWORD ?? 'demo-password-2026'
const accountantEmail = 'regnskab@businessesbjerg.com'

// ---------------------------------------------------------------------------------------------------
// Dates relative to today, so the data is valid (notice periods!) whenever the script is run.

const pad = (n: number) => String(n).padStart(2, '0')
const iso = (d: Date) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
const addDays = (d: Date, days: number) => new Date(d.getFullYear(), d.getMonth(), d.getDate() + days)
const today = new Date(new Date().getFullYear(), new Date().getMonth(), new Date().getDate())

/** The first Monday at least `days` days from today. */
function mondayAfter(days: number): Date {
  let d = addDays(today, days)
  while (d.getDay() !== 1) d = addDays(d, 1)
  return d
}

/** A block of `workdays` working days (Mon–Fri) starting on a Monday. */
function block(start: Date, workdays: number): { from: string; to: string } {
  const weeks = Math.floor((workdays - 1) / 5)
  const extra = (workdays - 1) % 5
  return { from: iso(start), to: iso(addDays(start, weeks * 7 + extra)) }
}

/** Main holiday: 3 weeks from the first Monday of July, at least 3 months away (the notice rule). */
function mainHolidayStart(): Date {
  for (let year = today.getFullYear(); ; year++) {
    let d = new Date(year, 6, 1)
    while (d.getDay() !== 1) d = addDays(d, 1)
    if (d >= new Date(today.getFullYear(), today.getMonth() + 3, today.getDate())) return d
  }
}

// ---------------------------------------------------------------------------------------------------
// Demo people. Invented names – no real persons.

const fullTime: ScheduleDayDto[] = [1, 2, 3, 4, 5].map((weekday) => ({
  weekday,
  start: '08:00',
  end: weekday === 5 ? '15:00' : '15:30',
}))
const fridayOff = fullTime.map((d) => (d.weekday === 5 ? { weekday: 5, start: null, end: null } : d)) // 30 h
const twentyHours: ScheduleDayDto[] = [1, 2, 3, 4, 5].map((weekday) =>
  weekday <= 3 ? { weekday, start: '08:00', end: '14:40' } : { weekday, start: null, end: null },
)

type Plan = { account: HolidayAccount; start: Date; workdays: number; main?: boolean; approve: boolean }

interface DemoEmployee {
  firstName: string
  lastName: string
  start: string
  schedule: ScheduleDayDto[]
  laterSchedule?: { from: string; days: ScheduleDayDto[] }
  leftOn?: string
  holidays: Plan[]
}

const soon = mondayAfter(10) // week 6 needs no notice – this shows up in the calendar right away
const inSixWeeks = mondayAfter(35) // other holiday needs 1 month notice
const inNineWeeks = mondayAfter(63)
const summer = mainHolidayStart()

const people: DemoEmployee[] = [
  {
    firstName: 'Mette', lastName: 'Kjær', start: '2021-03-01', schedule: fullTime, // also holds the accountant login
    holidays: [{ account: 'Week6', start: soon, workdays: 2, approve: true }, { account: 'Weeks1to5', start: summer, workdays: 15, main: true, approve: true }],
  },
  {
    firstName: 'Lars', lastName: 'Holm', start: '2022-08-15', schedule: fridayOff,
    holidays: [{ account: 'Weeks1to5', start: inSixWeeks, workdays: 4, approve: true }],
  },
  {
    firstName: 'Sofie', lastName: 'Bach', start: '2023-01-02', schedule: fullTime,
    holidays: [
      { account: 'Week6', start: soon, workdays: 3, approve: false },
      { account: 'Weeks1to5', start: addDays(summer, 7), workdays: 15, main: true, approve: false },
    ],
  },
  {
    firstName: 'Jonas', lastName: 'Friis', start: '2020-05-01', schedule: fullTime,
    holidays: [{ account: 'Weeks1to5', start: inSixWeeks, workdays: 5, approve: true }],
  },
  {
    firstName: 'Ida', lastName: 'Lund', start: '2024-02-01', schedule: twentyHours,
    holidays: [{ account: 'Weeks1to5', start: inNineWeeks, workdays: 3, approve: false }],
  },
  {
    firstName: 'Kasper', lastName: 'Dahl', start: '2019-09-01', schedule: fullTime,
    laterSchedule: { from: '2026-09-01', days: fridayOff }, // went from full time to 30 hours
    holidays: [{ account: 'Week6', start: addDays(soon, 7), workdays: 5, approve: true }],
  },
  {
    firstName: 'Line', lastName: 'Vestergaard', start: '2022-01-03', schedule: fullTime,
    holidays: [{ account: 'Weeks1to5', start: inNineWeeks, workdays: 5, approve: true }],
  },
  { firstName: 'Mads', lastName: 'Krogh', start: '2025-04-01', schedule: fullTime, holidays: [] },
  {
    firstName: 'Freja', lastName: 'Skov', start: '2023-06-01', schedule: fullTime,
    holidays: [{ account: 'Weeks1to5', start: addDays(summer, 14), workdays: 15, main: true, approve: true }],
  },
  { firstName: 'Rasmus', lastName: 'Bjerre', start: '2021-11-01', schedule: fullTime, leftOn: '2026-10-31', holidays: [] },
]

const emailOf = (p: DemoEmployee) =>
  `${p.firstName}.${p.lastName}`.toLowerCase().replace(/æ/g, 'ae').replace(/ø/g, 'oe').replace(/å/g, 'aa') +
  '@businessesbjerg.com'

// ---------------------------------------------------------------------------------------------------
// API helpers

const sleep = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms))

async function describe(error: unknown): Promise<string> {
  if (error instanceof Response) {
    const body = (error as Response & { error?: unknown }).error
    return `HTTP ${error.status} ${JSON.stringify(body ?? '')}`
  }
  return String(error)
}

/** Logs in; waits and retries when the API's login rate limit (5 per minute) answers 429. */
async function login(email: string, password: string): Promise<Api<unknown>> {
  const anonymous = new Api({ baseUrl: apiUrl })
  for (;;) {
    try {
      const { token } = await anonymous.api.authLogin({ email, password })
      return new Api({ baseUrl: apiUrl, baseApiParams: { headers: { Authorization: `Bearer ${token}` } } })
    } catch (error) {
      if (error instanceof Response && error.status === 429) {
        console.log('  … login rate limit reached (5 per minute), waiting 60 s')
        await sleep(61_000)
        continue
      }
      throw new Error(`Login as ${email} failed: ${await describe(error)}`)
    }
  }
}

async function step<T>(label: string, action: () => Promise<T>): Promise<T | undefined> {
  try {
    const result = await action()
    console.log(`  ✓ ${label}`)
    return result
  } catch (error) {
    console.log(`  ✗ ${label}: ${await describe(error)}`)
    return undefined
  }
}

// ---------------------------------------------------------------------------------------------------

async function main() {
  if (!ownerPassword) {
    console.error('Set SEED_OWNER_PASSWORD to the system owner password (see `dotnet user-secrets list`).')
    process.exit(1)
  }
  const isLocal = /^https?:\/\/(localhost|127\.0\.0\.1)(:\d+)?$/.test(apiUrl)
  if (!isLocal && process.env.SEED_ALLOW_REMOTE !== 'yes') {
    console.error(`Refusing to seed ${apiUrl}. Set SEED_ALLOW_REMOTE=yes if you really mean a deployed system.`)
    process.exit(1)
  }

  console.log(`Seeding ${apiUrl}`)
  const owner = await login(ownerEmail, ownerPassword)

  const existing = await owner.api.employeesGetAll()
  if (existing.some((e) => e.email === emailOf(people[0]))) {
    console.log('Demo data is already there – nothing to do.')
    return
  }

  console.log('Public holidays and company days off')
  for (const year of [today.getFullYear(), today.getFullYear() + 1]) {
    await step(`Danish holidays ${year}`, () => owner.api.daysOffImportDanish(year, { includeCompanyDays: true }))
  }

  console.log('Employees, schedules and logins')
  const ids = new Map<DemoEmployee, string>()
  for (const p of people) {
    const created = await step(`${p.firstName} ${p.lastName}`, () =>
      owner.api.employeesCreate({
        firstName: p.firstName,
        lastName: p.lastName,
        email: emailOf(p),
        employmentStart: p.start,
        schedule: p.schedule,
      }),
    )
    if (!created?.id) continue
    ids.set(p, created.id)

    if (p.laterSchedule) {
      const later = p.laterSchedule
      await step('  new schedule', () => owner.api.employeesAddSchedule(created.id!, { validFrom: later.from, days: later.days }))
    }
    await step('  login', () =>
      owner.api.usersCreate({ email: emailOf(p), password: demoPassword, role: 'Employee', employeeId: created.id }),
    )
    if (p.leftOn) {
      const end = p.leftOn
      await step('  employment ended', () => owner.api.employeesDeactivate(created.id!, { employmentEnd: end }))
    }
  }

  await step(`Accountant login ${accountantEmail}`, () =>
    owner.api.usersCreate({ email: accountantEmail, password: demoPassword, role: 'Accountant', employeeId: null }),
  )

  console.log('Holiday requests (made by the employees themselves)')
  const toApprove: { id: string; label: string }[] = []
  for (const p of people.filter((x) => x.holidays.length > 0 && ids.has(x))) {
    const employee = await login(emailOf(p), demoPassword)
    for (const h of p.holidays) {
      const { from, to } = block(h.start, h.workdays)
      const label = `${p.firstName}: ${h.account} ${from} – ${to}${h.main ? ' (main holiday)' : ''}`
      const request = await step(label, () =>
        employee.api.holidayRequestsCreate({ account: h.account, from, to, isMainHoliday: h.main ?? false }),
      )
      if (request?.id && h.approve) toApprove.push({ id: request.id, label })
    }
  }

  console.log('Approvals (by the accountant)')
  const accountant = await login(accountantEmail, demoPassword)
  for (const { id, label } of toApprove) {
    await step(`approve ${label}`, () => accountant.api.approvalsApprove(id, { comment: 'Approved (demo data)' }))
  }

  console.log(`
Done. Demo logins (password: ${demoPassword}):
  Accountant:  ${accountantEmail}
  Employees:   ${people.map(emailOf).slice(0, 3).join(', ')}, …
  Owner:       ${ownerEmail} (your own password)`)
}

main().catch((error: unknown) => {
  console.error(error instanceof Error ? error.message : error)
  process.exit(1)
})
