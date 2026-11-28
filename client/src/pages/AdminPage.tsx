import DaysOffAdmin from '../features/admin/DaysOffAdmin.tsx'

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
        <p className="placeholder">Rule parameters with start dates and presets will be managed here.</p>
      </div>
    </section>
  )
}
