import { useState, type FormEvent } from 'react'
import { api } from '../../api/client.ts'
import type { EmployeeDto } from '../../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../../api/problems.ts'
import { FieldErrors, FormProblem } from './FormErrors.tsx'

// Forms on the employee detail page that only the system owner sees (the API enforces the same).

export function EditEmployeeForm({ employee, onSaved }: { employee: EmployeeDto; onSaved: (e: EmployeeDto) => void }) {
  const [firstName, setFirstName] = useState(employee.firstName ?? '')
  const [lastName, setLastName] = useState(employee.lastName ?? '')
  const [email, setEmail] = useState(employee.email ?? '')
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [saved, setSaved] = useState(false)
  const [saving, setSaving] = useState(false)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSaving(true)
    setProblem(null)
    setSaved(false)
    try {
      onSaved(await api.api.employeesUpdate(employee.id ?? '', { firstName, lastName, email }))
      setSaved(true)
    } catch (error) {
      setProblem(readProblem(error))
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="form" onSubmit={handleSubmit} noValidate>
      <div className="form-row">
        <label>
          First name
          <input value={firstName} onChange={(e) => setFirstName(e.target.value)} />
          <FieldErrors problem={problem} field="firstname" />
        </label>
        <label>
          Last name
          <input value={lastName} onChange={(e) => setLastName(e.target.value)} />
          <FieldErrors problem={problem} field="lastname" />
        </label>
      </div>
      <label>
        Email
        <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} />
        <FieldErrors problem={problem} field="email" />
      </label>
      <FormProblem problem={problem} shownFields={['firstname', 'lastname', 'email']} />
      {saved && <p className="success">Saved.</p>}
      <div>
        <button type="submit" className="button" disabled={saving}>
          Save changes
        </button>
      </div>
    </form>
  )
}

export function DeactivateForm({ employee, onSaved }: { employee: EmployeeDto; onSaved: (e: EmployeeDto) => void }) {
  const [employmentEnd, setEmploymentEnd] = useState(employee.employmentEnd ?? '')
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [saving, setSaving] = useState(false)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSaving(true)
    setProblem(null)
    try {
      onSaved(await api.api.employeesDeactivate(employee.id ?? '', { employmentEnd: employmentEnd || null }))
    } catch (error) {
      setProblem(readProblem(error))
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="form" onSubmit={handleSubmit} noValidate>
      <p>Ends the employment (resignation or dismissal). The employee and all history are kept.</p>
      <label>
        Last day of employment
        <input type="date" value={employmentEnd} onChange={(e) => setEmploymentEnd(e.target.value)} />
        <FieldErrors problem={problem} field="employmentend" />
      </label>
      <FormProblem problem={problem} shownFields={['employmentend']} />
      <div>
        <button type="submit" className="button secondary" disabled={saving}>
          {employee.employmentEnd ? 'Change end date' : 'End employment'}
        </button>
      </div>
    </form>
  )
}

/** Gives the employee a login (role Employee, linked to this employee). */
export function CreateLoginForm({ employee, onCreated }: { employee: EmployeeDto; onCreated: () => void }) {
  const [password, setPassword] = useState('')
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [saving, setSaving] = useState(false)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSaving(true)
    setProblem(null)
    try {
      await api.api.usersCreate({ email: employee.email, password, role: 'Employee', employeeId: employee.id })
      setPassword('')
      onCreated()
    } catch (error) {
      setProblem(readProblem(error))
    } finally {
      setSaving(false)
    }
  }

  return (
    <form className="form" onSubmit={handleSubmit} noValidate>
      <p>
        No login yet. Create one with the email <strong>{employee.email}</strong> and a first password (at least 12
        characters) that you hand over to the employee.
      </p>
      <label>
        Password
        <input type="password" autoComplete="new-password" value={password} onChange={(e) => setPassword(e.target.value)} />
        <FieldErrors problem={problem} field="password" />
      </label>
      <FormProblem problem={problem} shownFields={['password']} />
      <div>
        <button type="submit" className="button" disabled={saving}>
          Create login
        </button>
      </div>
    </form>
  )
}
