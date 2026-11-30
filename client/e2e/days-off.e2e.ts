import { expect, test } from '@playwright/test'
import { logInAsOwner } from './helpers.ts'

const year = 2030 // a year no other test uses

test('the owner imports Danish public holidays and the calendar greys them out', async ({ page }) => {
  await logInAsOwner(page)
  await page.goto('/admin')

  const nextYear = page.getByRole('button', { name: 'Next year' })
  for (let y = new Date().getFullYear(); y < year; y++) await nextYear.click()
  await page.getByRole('button', { name: `Add Danish public holidays for ${year}` }).click()

  // First run adds them, later runs find them already there – both are fine.
  await expect(page.locator('.success')).toContainText(String(year))
  await expect(page.getByRole('row', { name: /Juledag/ })).toBeVisible()
  await expect(page.getByRole('row', { name: /Juleaftensdag/ })).toBeVisible()

  // The calendar marks them as days off (title = name of the day).
  await page.goto(`/calendar?month=${year}-12`)
  await expect(page.getByRole('heading', { name: `December ${year}` })).toBeVisible()
  await expect(page.locator('thead th.off[title="Juledag"]')).toHaveCount(1)
  await expect(page.locator('thead th.off[title="Juleaftensdag"]')).toHaveCount(1)
})
