import { expect, test } from '@playwright/test'
import { createEmployee, logInAsOwner, uniqueEmail } from './helpers.ts'

test('the system owner creates a part-time employee and changes the schedule later', async ({ page }) => {
  await logInAsOwner(page)
  const email = uniqueEmail('anna')

  // New employee with Friday off: 4 × 7.5 h = 30 h per week.
  await page.goto('/employees')
  await page.getByRole('link', { name: 'New employee' }).click()
  await expect(page.getByRole('heading', { name: 'New employee' })).toBeVisible()
  const detailUrl = await createEmployee(page, { firstName: 'Anna', lastName: 'Hansen', email, daysOff: ['Friday'] })

  await expect(page.getByText('30.00 hours per week')).toBeVisible()

  // A new schedule from 1 June: Thursday off as well → 22.5 h. The old period is closed, not changed.
  await page.getByLabel('New schedule starts').fill('2026-06-01')
  await page.getByLabel('Thursday is a working day').uncheck()
  await page.getByRole('button', { name: 'Start new schedule' }).click()

  const card = page.locator('.card', { has: page.getByRole('heading', { name: 'Work schedule history' }) })
  const periods = card.getByRole('table').first().locator('tbody tr') // newest first
  await expect(periods).toHaveCount(2)
  await expect(periods.first()).toContainText('22.50')
  await expect(periods.last()).toContainText('31 May 2026')

  // The employee is in the list and can be found by search.
  await page.goto('/employees')
  await page.getByLabel('Search employees').fill(email)
  await expect(page.getByRole('row')).toHaveCount(2) // header + Anna
  await page.getByRole('link', { name: 'Anna Hansen' }).click()
  await expect(page).toHaveURL(detailUrl)
})

test('the server rejects an email outside the organisation and the form shows why', async ({ page }) => {
  await logInAsOwner(page)
  await page.goto('/employees/new')

  await page.getByLabel('First name').fill('Eve')
  await page.getByLabel('Last name').fill('Outsider')
  await page.getByLabel('Email').fill('eve@gmail.com')
  await page.getByLabel('Employment start').fill('2026-01-01')
  await page.getByRole('button', { name: 'Create employee' }).click()

  await expect(page.getByText('Email must end with @businessesbjerg.com.')).toBeVisible()
  await expect(page).toHaveURL(/\/employees\/new/)
})
