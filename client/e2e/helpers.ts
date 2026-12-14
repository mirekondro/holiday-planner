import { expect, type Page } from '@playwright/test'
import { e2eOwner } from './env.ts'

export { e2eOwner }

/** A fresh organisation email, so tests never collide with data from earlier runs. */
export function uniqueEmail(name: string): string {
  return `${name}-${Date.now()}-${Math.floor(Math.random() * 1e6)}@businessesbjerg.com`
}

export async function logIn(page: Page, email: string, password: string) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Log in' }).click()
  await expect(page.getByRole('button', { name: 'Log out' })).toBeVisible()
}

export const logInAsOwner = (page: Page) => logIn(page, e2eOwner.email, e2eOwner.password)

export async function logOut(page: Page) {
  await page.getByRole('button', { name: 'Log out' }).click()
  await expect(page).toHaveURL(/\/login/)
}

/** Creates an employee through the UI (full-time week unless days are unticked) and returns its detail URL. */
export async function createEmployee(
  page: Page,
  person: { firstName: string; lastName: string; email: string; start?: string; daysOff?: string[] },
): Promise<string> {
  await page.goto('/employees/new')
  await page.getByLabel('First name').fill(person.firstName)
  await page.getByLabel('Last name').fill(person.lastName)
  await page.getByLabel('Email').fill(person.email)
  await page.getByLabel('Employment start').fill(person.start ?? '2026-01-01')
  for (const day of person.daysOff ?? []) await page.getByLabel(`${day} is a working day`).uncheck()
  await page.getByRole('button', { name: 'Create employee' }).click()

  await expect(page.getByRole('heading', { level: 1, name: `${person.firstName} ${person.lastName}` })).toBeVisible()
  return new URL(page.url()).pathname
}
