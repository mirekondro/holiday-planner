import { expect, test } from '@playwright/test'
import { createEmployee, logIn, logInAsOwner, logOut, uniqueEmail } from './helpers.ts'

test('an employee only sees their own pages and their own work schedule', async ({ page }) => {
  const password = 'employee-password-1234'
  const myEmail = uniqueEmail('bo')

  // The owner creates two employees and gives one of them a login.
  await logInAsOwner(page)
  const colleagueUrl = await createEmployee(page, { firstName: 'Carl', lastName: 'Colleague', email: uniqueEmail('carl') })
  const myUrl = await createEmployee(page, { firstName: 'Bo', lastName: 'Jensen', email: myEmail })

  const loginCard = page.locator('.card', { has: page.getByRole('heading', { name: 'Login' }) })
  await loginCard.getByLabel('Password').fill(password)
  await loginCard.getByRole('button', { name: 'Create login' }).click()
  await expect(loginCard).toContainText(`Has a login: ${myEmail}`)
  await logOut(page)

  // The employee logs in and lands on their own start page.
  await logIn(page, myEmail, password)
  await expect(page).toHaveURL(/\/my-holiday/)
  const nav = page.getByRole('navigation', { name: 'Main navigation' })
  await expect(nav.getByRole('link', { name: 'My holiday' })).toBeVisible()
  await expect(nav.getByRole('link', { name: 'Admin' })).toHaveCount(0)
  await expect(nav.getByRole('link', { name: 'Approvals' })).toHaveCount(0)

  // Typing the URL of an owner page does not help.
  await page.goto('/admin')
  await expect(page.getByRole('heading', { name: 'No access' })).toBeVisible()

  // Own schedule: visible. Colleague's schedule: not shown (and the API would answer 403).
  await page.goto(myUrl)
  await expect(page.getByRole('heading', { name: 'Work schedule history' })).toBeVisible()
  await expect(page.getByRole('heading', { name: 'Change schedule' })).toHaveCount(0) // only accountant/owner

  await page.goto(colleagueUrl)
  await expect(page.getByRole('heading', { level: 1, name: 'Carl Colleague' })).toBeVisible()
  await expect(page.getByRole('heading', { name: 'Work schedule history' })).toHaveCount(0)
})
