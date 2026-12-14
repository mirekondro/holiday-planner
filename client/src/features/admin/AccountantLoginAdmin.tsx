import { useEffect, useState, type FormEvent } from 'react'
import { api } from '../../api/client.ts'
import type { UserDto } from '../../api/generated/Api.ts'
import { readProblem, type ProblemInfo } from '../../api/problems.ts'
import { organizationDomain } from '../../auth/access.ts'
import { FieldErrors, FormProblem } from '../employees/FormErrors.tsx'
import { findAccountant } from './users.ts'

export default function AccountantLoginAdmin() {
  const [accountant, setAccountant] = useState<UserDto | null | undefined>(undefined)
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [problem, setProblem] = useState<ProblemInfo | null>(null)
  const [busy, setBusy] = useState(false)
  const [reload, setReload] = useState(0)

  useEffect(() => {
    let cancelled = false
    api.api
      .usersGetAll()
      .then((users) => !cancelled && setAccountant(findAccountant(users) ?? null))
      .catch((error: unknown) => !cancelled && setProblem(readProblem(error)))
    return () => {
      cancelled = true
    }
  }, [reload])

  async function create(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBusy(true)
    setProblem(null)
    try {
      await api.api.usersCreate({ email, password, role: 'Accountant', employeeId: null })
      setEmail('')
      setPassword('')
      setReload((n) => n + 1)
    } catch (error) {
      setProblem(readProblem(error))
    } finally {
      setBusy(false)
    }
  }

  if (accountant === undefined && !problem) return <p>Loading…</p>

  if (accountant)
    return (
      <p>
        The accountant logs in as <strong>{accountant.email}</strong>. There can only be one accountant login.
      </p>
    )

  return (
    <form className="form" onSubmit={create} noValidate>
      <p>There is no accountant login yet. The accountant approves and declines holiday requests.</p>
      <div className="form-row">
        <label>
          Email
          <input
            type="email"
            value={email}
            placeholder={`regnskab${organizationDomain}`}
            autoComplete="off"
            onChange={(e) => setEmail(e.target.value)}
          />
          <FieldErrors problem={problem} field="email" />
        </label>
        <label>
          Password (at least 12 characters)
          <input
            type="password"
            value={password}
            autoComplete="new-password"
            onChange={(e) => setPassword(e.target.value)}
          />
          <FieldErrors problem={problem} field="password" />
        </label>
      </div>
      <FormProblem problem={problem} shownFields={['email', 'password']} />
      <div>
        <button type="submit" className="button" disabled={busy}>
          Create accountant login
        </button>
      </div>
    </form>
  )
}
