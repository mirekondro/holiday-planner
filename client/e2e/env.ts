// Values shared by playwright.config.ts (which starts the API with them) and the tests.

/** The system owner the API creates on first start of the E2E database. */
export const e2eOwner = {
  email: 'e2e-owner@businessesbjerg.com',
  password: process.env.E2E_OWNER_PASSWORD ?? 'e2e-owner-password-1234',
}
