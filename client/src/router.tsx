import { lazy } from 'react'
import { createBrowserRouter } from 'react-router-dom'
import { pageRoles } from './auth/access.ts'
import RequireAuth, { HomeRedirect } from './auth/RequireAuth.tsx'
import AppLayout from './layouts/AppLayout.tsx'
import LoginPage from './pages/LoginPage.tsx'
import NotFoundPage from './pages/NotFoundPage.tsx'
import { paths } from './paths.ts'

// Code splitting (sustainability / Lighthouse): every page behind the login is its own JavaScript file,
// downloaded only when someone opens it. The login page – the first thing everyone loads – stays in the
// main bundle so it appears without an extra request. AppLayout shows a fallback while a page loads.
// (Fast refresh does not matter for this file, so the lint rule about component-only files is off here.)
/* oxlint-disable react/only-export-components */
const AdminPage = lazy(() => import('./pages/AdminPage.tsx'))
const ApprovalsPage = lazy(() => import('./pages/ApprovalsPage.tsx'))
const BalancesPage = lazy(() => import('./pages/BalancesPage.tsx'))
const CalendarPage = lazy(() => import('./pages/CalendarPage.tsx'))
const EmployeeDetailPage = lazy(() => import('./pages/EmployeeDetailPage.tsx'))
const EmployeesPage = lazy(() => import('./pages/EmployeesPage.tsx'))
const MyHolidayPage = lazy(() => import('./pages/MyHolidayPage.tsx'))
const NewEmployeePage = lazy(() => import('./pages/NewEmployeePage.tsx'))

export const router = createBrowserRouter([
  // Login is outside the layout – no navigation before you are signed in.
  { path: paths.login, element: <LoginPage /> },
  {
    path: '/',
    // Everything inside the layout needs a logged-in user; some pages also need a specific role.
    element: (
      <RequireAuth>
        <AppLayout />
      </RequireAuth>
    ),
    errorElement: <NotFoundPage />,
    children: [
      { index: true, element: <HomeRedirect /> },
      {
        path: 'my-holiday',
        element: (
          <RequireAuth roles={pageRoles.myHoliday}>
            <MyHolidayPage />
          </RequireAuth>
        ),
      },
      { path: 'calendar', element: <CalendarPage /> },
      { path: 'employees', element: <EmployeesPage /> },
      {
        path: 'employees/new',
        element: (
          <RequireAuth roles={pageRoles.manageEmployees}>
            <NewEmployeePage />
          </RequireAuth>
        ),
      },
      { path: 'employees/:employeeId', element: <EmployeeDetailPage /> },
      {
        path: 'approvals',
        element: (
          <RequireAuth roles={pageRoles.approvals}>
            <ApprovalsPage />
          </RequireAuth>
        ),
      },
      {
        path: 'balances',
        element: (
          <RequireAuth roles={pageRoles.balances}>
            <BalancesPage />
          </RequireAuth>
        ),
      },
      {
        path: 'admin',
        element: (
          <RequireAuth roles={pageRoles.admin}>
            <AdminPage />
          </RequireAuth>
        ),
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])
