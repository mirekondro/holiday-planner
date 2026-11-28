import { useEffect, useState, type FormEvent } from 'react'
import { api } from '../../api/client.ts'
import type { DayOffDto, DayOffType } from '../../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../../api/problems.ts'
import { formatDate } from '../employees/employee.ts'
import { FieldErrors, FormProblem } from '../employees/FormErrors.tsx'
import '../employees/employees.css'

const typeLabel: Record<DayOffType, string> = {
  PublicHoliday: 'Public holiday',
  CompanyDayOff: 'Company day off',
}

const weekday = new Intl.DateTimeFormat('en-GB', { weekday: 'short' })

function weekdayOf(isoDate: string | undefined): string {
  if (!isoDate) return ''
  const [y, m, d] = isoDate.split('-').map(Number)
  return weekday.format(new Date(y, m - 1, d))
}

/** System owner: public holidays and company days off for one year. Nobody works on these days. */
export default function DaysOffAdmin() {
  const [year, setYear] = useState(() => new Date().getFullYear())
  const [days, setDays] = useState<DayOffDto[] | null>(null)
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [message, setMessage] = useState<string | null>(null)
  const [reload, setReload] = useState(0)

  const [day, setDay] = useState('')
  const [name, setName] = useState('')
  const [type, setType] = useState<DayOffType>('CompanyDayOff')
  const [includeCompanyDays, setIncludeCompanyDays] = useState(true)
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    let cancelled = false
    api.api
      .daysOffGetAll({ year })
      .then((list) => !cancelled && setDays(list))
      .catch((error: unknown) => !cancelled && setProblem(readProblem(error)))
    return () => {
      cancelled = true
    }
  }, [year, reload])

  async function run(action: () => Promise<string>) {
    setBusy(true)
    setProblem(null)
    setMessage(null)
    try {
      setMessage(await action())
      setReload((n) => n + 1)
    } catch (error) {
      setProblem(readProblem(error))
    } finally {
      setBusy(false)
    }
  }

  const importDanish = () =>
    run(async () => {
      const added = await api.api.daysOffImportDanish(year, { includeCompanyDays })
      return added.length === 0 ? `All days for ${year} were already there.` : `Added ${added.length} days for ${year}.`
    })

  const remove = (dayOff: DayOffDto) =>
    run(async () => {
      await api.api.daysOffDelete(dayOff.id ?? '')
      return `Removed ${dayOff.name}.`
    })

  function add(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    void run(async () => {
      const created = await api.api.daysOffCreate({ day: day || null, name, type })
      setDay('')
      setName('')
      return `Added ${created.name}.`
    })
  }

  const changeYear = (delta: number) => {
    setDays(null)
    setYear((y) => y + delta)
  }

  return (
    <>
      <div className="toolbar">
        <button type="button" className="button secondary" onClick={() => changeYear(-1)} aria-label="Previous year">
          ‹
        </button>
        <strong>{year}</strong>
        <button type="button" className="button secondary" onClick={() => changeYear(1)} aria-label="Next year">
          ›
        </button>
        <button type="button" className="button" onClick={importDanish} disabled={busy}>
          Add Danish public holidays for {year}
        </button>
        <label>
          <input type="checkbox" checked={includeCompanyDays} onChange={(e) => setIncludeCompanyDays(e.target.checked)} />{' '}
          also 24 and 31 December
        </label>
      </div>

      {message && <p className="success">{message}</p>}
      <FormProblem problem={problem} shownFields={['day', 'name', 'type']} />

      {days === null && <p>Loading…</p>}
      {days?.length === 0 && <p>No days off for {year} yet.</p>}
      {days && days.length > 0 && (
        <table className="data-table">
          <thead>
            <tr>
              <th scope="col">Date</th>
              <th scope="col">Day</th>
              <th scope="col">Name</th>
              <th scope="col">Type</th>
              <th scope="col">
                <span className="visually-hidden">Actions</span>
              </th>
            </tr>
          </thead>
          <tbody>
            {days.map((d) => (
              <tr key={d.id}>
                <td>{formatDate(d.day)}</td>
                <td>{weekdayOf(d.day)}</td>
                <td>{d.name}</td>
                <td>
                  <span className={d.type === 'PublicHoliday' ? 'badge' : 'badge inactive'}>
                    {d.type ? typeLabel[d.type] : ''}
                  </span>
                </td>
                <td>
                  <button type="button" className="button secondary" onClick={() => remove(d)} disabled={busy}>
                    Remove
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      <h3>Add a day off</h3>
      <form className="form" onSubmit={add} noValidate>
        <div className="form-row">
          <label>
            Date
            <input type="date" value={day} onChange={(e) => setDay(e.target.value)} />
            <FieldErrors problem={problem} field="day" />
          </label>
          <label>
            Name
            <input value={name} maxLength={100} placeholder="e.g. Grundlovsdag" onChange={(e) => setName(e.target.value)} />
            <FieldErrors problem={problem} field="name" />
          </label>
          <label>
            Type
            <select value={type} onChange={(e) => setType(e.target.value as DayOffType)}>
              <option value="CompanyDayOff">Company day off</option>
              <option value="PublicHoliday">Public holiday</option>
            </select>
          </label>
        </div>
        <div>
          <button type="submit" className="button" disabled={busy}>
            Add day off
          </button>
        </div>
      </form>
    </>
  )
}
