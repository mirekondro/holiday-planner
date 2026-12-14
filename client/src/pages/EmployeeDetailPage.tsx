import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { api } from '../api/client.ts'
import type { EmployeeDto, UserDto, WorkSchedulePeriodDto } from '../api/generated/Api.ts'
import { readProblem } from '../api/problems.ts'
import { canAccess, pageRoles } from '../auth/access.ts'
import { useSession } from '../auth/useAuth.ts'
import { formatDate, fullName, isActive, todayIso } from '../features/employees/employee.ts'
import { CreateLoginForm, DeactivateForm, EditEmployeeForm } from '../features/employees/EmployeeAdminForms.tsx'
import EmployerCancellation from '../features/employees/EmployerCancellation.tsx'
import HolidayObstacle from '../features/employees/HolidayObstacle.tsx'
import SettlementPanel from '../features/settlements/SettlementPanel.tsx'
import '../features/employees/employees.css'
import { ChangeScheduleForm, ScheduleHistoryTable } from '../features/employees/ScheduleHistory.tsx'
import { paths } from '../paths.ts'

type Load<T> = { status: 'loading' } | { status: 'loaded'; value: T } | { status: 'error'; message: string }

export default function EmployeeDetailPage() {
  const { employeeId = '' } = useParams<{ employeeId: string }>()
  const session = useSession()
  const role = session?.user.role
  const [today] = useState(todayIso)

  // What this user may do here. The API checks the same rules again on every request.
  const isOwner = role !== undefined && canAccess(role, pageRoles.manageEmployees)
  const canManageSchedules = role !== undefined && canAccess(role, pageRoles.manageSchedules)
  const canSeeSchedule = canManageSchedules || session?.user.employeeId === employeeId
  const isAccountant = role !== undefined && canAccess(role, pageRoles.approvals)

  const [employee, setEmployee] = useState<Load<EmployeeDto>>({ status: 'loading' })
  const [schedules, setSchedules] = useState<WorkSchedulePeriodDto[] | null>(null)
  const [login, setLogin] = useState<UserDto | null | undefined>(undefined) // undefined = not loaded
  const [reloadUsers, setReloadUsers] = useState(0)

  useEffect(() => {
    let cancelled = false
    api.api
      .employeesGet(employeeId)
      .then((value) => !cancelled && setEmployee({ status: 'loaded', value }))
      .catch((error: unknown) => !cancelled && setEmployee({ status: 'error', message: readProblem(error).title }))
    if (canSeeSchedule)
      api.api
        .employeesGetSchedules(employeeId)
        .then((value) => !cancelled && setSchedules(value))
        .catch(() => !cancelled && setSchedules([]))
    return () => {
      cancelled = true
    }
  }, [employeeId, canSeeSchedule])

  useEffect(() => {
    if (!isOwner) return
    let cancelled = false
    api.api
      .usersGetAll()
      .then((users) => !cancelled && setLogin(users.find((u) => u.employeeId === employeeId) ?? null))
      .catch(() => !cancelled && setLogin(null))
    return () => {
      cancelled = true
    }
  }, [employeeId, isOwner, reloadUsers])

  const back = (
    <p>
      <Link to={paths.employees}>← Employees</Link>
    </p>
  )

  if (employee.status === 'loading') return <section>{back}<p>Loading…</p></section>
  if (employee.status === 'error')
    return (
      <section>
        {back}
        <p role="alert" className="placeholder">
          {employee.message}
        </p>
      </section>
    )

  const e = employee.value
  const updateEmployee = (value: EmployeeDto) => setEmployee({ status: 'loaded', value })
  const current = schedules?.at(-1)

  return (
    <section>
      {back}
      <h1>
        {fullName(e)}{' '}
        {isActive(e, today) ? <span className="badge">Active</span> : <span className="badge inactive">Left</span>}
      </h1>

      <div className="card">
        <dl className="facts">
          <dt>Email</dt>
          <dd>{e.email}</dd>
          <dt>Employed</dt>
          <dd>
            {formatDate(e.employmentStart)} – {e.employmentEnd ? formatDate(e.employmentEnd) : 'now'}
          </dd>
          {current && (
            <>
              <dt>Current schedule</dt>
              <dd>{current.weeklyHours?.toFixed(2)} hours per week</dd>
            </>
          )}
        </dl>
      </div>

      <div className="card">
        <h2>Holiday balance</h2>
        <p className="placeholder">Balances for weeks 1–5 and the 6th holiday week will be shown here.</p>
      </div>

      {canSeeSchedule && (
        <div className="card">
          <h2>Work schedule history</h2>
          {schedules === null ? <p>Loading…</p> : <ScheduleHistoryTable periods={schedules} />}
          {canManageSchedules && schedules !== null && isActive(e, today) && (
            <>
              <h2>Change schedule</h2>
              <ChangeScheduleForm
                key={current?.id ?? 'none'}
                employeeId={employeeId}
                current={current}
                onSaved={setSchedules}
              />
            </>
          )}
        </div>
      )}

      {isAccountant && (
        <div className="card">
          <h2>Cancel approved holiday</h2>
          <EmployerCancellation employeeId={employeeId} />
        </div>
      )}

      {isAccountant && (
        <div className="card">
          <h2>Illness before or during holiday</h2>
          <HolidayObstacle employeeId={employeeId} />
        </div>
      )}

      {isAccountant && (
        <div className="card">
          <h2>Payout and holiday fund</h2>
          <SettlementPanel employeeId={employeeId} />
        </div>
      )}

      {isOwner && (
        <>
          <div className="card">
            <h2>Edit details</h2>
            <EditEmployeeForm employee={e} onSaved={updateEmployee} />
          </div>

          <div className="card">
            <h2>Login</h2>
            {login === undefined && <p>Loading…</p>}
            {login && (
              <p>
                Has a login: <strong>{login.email}</strong>
              </p>
            )}
            {login === null && <CreateLoginForm employee={e} onCreated={() => setReloadUsers((n) => n + 1)} />}
          </div>

          <div className="card">
            <h2>End employment</h2>
            <DeactivateForm employee={e} onSaved={updateEmployee} />
          </div>
        </>
      )}
    </section>
  )
}
