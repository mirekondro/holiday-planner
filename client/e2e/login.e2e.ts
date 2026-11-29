import { expect, test } from '@playwright/test'
import { e2eOwner, logInAsOwner } from './helpers.ts'

test('a visitor is sent to the login page, and a wrong password is rejected', async ({ page }) => {
  await page.goto('/employees')
  await expect(page).toHaveURL(/\/login/)

  await page.getByLabel('Email').fill(e2eOwner.email)
  await page.getByLabel('Password').fill('definitely-not-the-password')
  await page.getByRole('button', { name: 'Log in' }).click()

  await expect(page.getByRole('alert')).toHaveText('Invalid email or password.')
  await expect(page).toHaveURL(/\/login/)
})

test('the system owner logs in, lands on Admin and stays logged in after a refresh', async ({ page }) => {
  await logInAsOwner(page)
  await expect(page).toHaveURL(/\/admin/)
  await expect(page.getByRole('heading', { name: 'Administration' })).toBeVisible()

  // Only the owner's pages are in the menu.
  const nav = page.getByRole('navigation', { name: 'Main navigation' })
  await expect(nav.getByRole('link', { name: 'Admin' })).toBeVisible()
  await expect(nav.getByRole('link', { name: 'My holiday' })).toHaveCount(0)

  await page.reload()
  await expect(page.getByRole('heading', { name: 'Administration' })).toBeVisible()
})
