import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api } from '../api/client.ts'
import { readProblem, type ProblemInfo } from '../api/problems.ts'
import { FieldErrors, FormProblem } from '../features/employees/FormErrors.tsx'
import ScheduleEditor from '../features/employees/ScheduleEditor.tsx'
import { fullTimeWeek, toScheduleDays, weekProblems } from '../features/employees/schedule.ts'
import '../features/employees/employees.css'
import { paths } from '../paths.ts'

const shownFields = ['firstname', 'lastname', 'email', 'employmentstart', 'schedule']

/** System owner only (see router). A new employee always gets a work schedule from day one. */
export default function NewEmployeePage() {
  const navigate = useNavigate()
  const [firstName, setFirstName] = useState('')
  const [lastName, setLastName] = useState('')
  const [email, setEmail] = useState('')
  const [employmentStart, setEmploymentStart] = useState('')
  const [week, setWeek] = useState(fullTimeWeek)
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [saving, setSaving] = useState(false)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    const scheduleProblems = weekProblems(week)
    if (scheduleProblems.length > 0) {
      setProblem({ status: null, title: 'Please fix the work schedule.', fields: { schedule: scheduleProblems } })
      return
    }

    setSaving(true)
    setProblem(null)
    try {
      const created = await api.api.employeesCreate({
        firstName,
        lastName,
        email,
        employmentStart: employmentStart || null,
        schedule: toScheduleDays(week),
      })
      navigate(paths.employee(created.id ?? ''))
    } catch (error) {
      setProblem(readProblem(error))
    } finally {
      setSaving(false)
    }
  }

  return (
    <section>
      <p>
        <Link to={paths.employees}>← Employees</Link>
      </p>
      <h1>New employee</h1>

      <form className="form" onSubmit={handleSubmit} noValidate>
        <div className="form-row">
          <label>
            First name
            <input value={firstName} onChange={(e) => setFirstName(e.target.value)} required maxLength={100} />
            <FieldErrors problem={problem} field="firstname" />
          </label>
          <label>
            Last name
            <input value={lastName} onChange={(e) => setLastName(e.target.value)} required maxLength={100} />
            <FieldErrors problem={problem} field="lastname" />
          </label>
        </div>

        <div className="form-row">
          <label>
            Email
            <input
              type="email"
              placeholder="name@businessesbjerg.com"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
            />
            <FieldErrors problem={problem} field="email" />
          </label>
          <label>
            Employment start
            <input type="date" value={employmentStart} onChange={(e) => setEmploymentStart(e.target.value)} required />
            <FieldErrors problem={problem} field="employmentstart" />
          </label>
        </div>

        <div>
          <span className="field-label">Work schedule (from the employment start)</span>
          <ScheduleEditor rows={week} onChange={setWeek} disabled={saving} />
          <FieldErrors problem={problem} field="schedule" />
        </div>

        <FormProblem problem={problem} shownFields={shownFields} />

        <div>
          <button type="submit" className="button" disabled={saving}>
            {saving ? 'Saving…' : 'Create employee'}
          </button>
        </div>
      </form>
    </section>
  )
}
