import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import type { EmployeeDto } from '../api/generated/Api.ts'
import { api } from '../api/client.ts'
import { readProblem } from '../api/problems.ts'
import { canAccess, pageRoles } from '../auth/access.ts'
import { useSession } from '../auth/useAuth.ts'
import { formatDate, fullName, isActive, matchesSearch, todayIso } from '../features/employees/employee.ts'
import '../features/employees/employees.css'
import { paths } from '../paths.ts'

type State =
  | { status: 'loading' }
  | { status: 'loaded'; employees: EmployeeDto[] }
  | { status: 'error'; message: string }

export default function EmployeesPage() {
  const session = useSession()
  const [state, setState] = useState<State>({ status: 'loading' })
  const [search, setSearch] = useState('')
  const [today] = useState(todayIso)

  useEffect(() => {
    let cancelled = false // ignore the answer if the page was left before it arrived
    api.api
      .employeesGetAll()
      .then((employees) => !cancelled && setState({ status: 'loaded', employees }))
      .catch((error: unknown) => !cancelled && setState({ status: 'error', message: readProblem(error).title }))
    return () => {
      cancelled = true
    }
  }, [])

  const canCreate = session && canAccess(session.user.role, pageRoles.manageEmployees)
  const shown = state.status === 'loaded' ? state.employees.filter((e) => matchesSearch(e, search)) : []

  return (
    <section>
      <h1>Employees</h1>

      <div className="toolbar">
        <input
          type="search"
          placeholder="Search name or email"
          aria-label="Search employees"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
        {canCreate && (
          <Link className="button" to={paths.newEmployee}>
            New employee
          </Link>
        )}
      </div>

      {state.status === 'loading' && <p>Loading…</p>}

      {state.status === 'error' && (
        <p role="alert" className="placeholder">
          {state.message}
        </p>
      )}

      {state.status === 'loaded' && shown.length === 0 && (
        <p>{state.employees.length === 0 ? 'No employees yet.' : 'No employees match your search.'}</p>
      )}

      {shown.length > 0 && (
        <table className="data-table">
          <thead>
            <tr>
              <th scope="col">Name</th>
              <th scope="col">Email</th>
              <th scope="col">Employed since</th>
              <th scope="col">Status</th>
            </tr>
          </thead>
          <tbody>
            {shown.map((employee) => (
              <tr key={employee.id}>
                <td>
                  <Link to={paths.employee(employee.id ?? '')}>{fullName(employee)}</Link>
                </td>
                <td>{employee.email}</td>
                <td>{formatDate(employee.employmentStart)}</td>
                <td>
                  {isActive(employee, today) ? (
                    <span className="badge">Active</span>
                  ) : (
                    <span className="badge inactive">Left {formatDate(employee.employmentEnd)}</span>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  )
}
