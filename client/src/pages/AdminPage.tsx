import AccountantLoginAdmin from '../features/admin/AccountantLoginAdmin.tsx'
import DaysOffAdmin from '../features/admin/DaysOffAdmin.tsx'
import RulesAdmin from '../features/admin/RulesAdmin.tsx'

export default function AdminPage() {
  return (
    <section>
      <h1>Administration</h1>

      <div className="card">
        <h2>Public holidays and days off</h2>
        <DaysOffAdmin />
      </div>

      <div className="card">
        <h2>Holiday rules</h2>
        <RulesAdmin />
      </div>

      <div className="card">
        <h2>Accountant login</h2>
        <AccountantLoginAdmin />
      </div>
    </section>
  )
}
