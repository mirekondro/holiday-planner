import { defineConfig, devices } from '@playwright/test'
import { e2eOwner } from './e2e/env.ts'

// End-to-end tests: a real browser against the real client, API and PostgreSQL.
// Playwright starts the API (port 5199) and the client (port 5174) itself, on other ports than
// `npm run dev` / `dotnet run`, so E2E can run while you are developing.
// Needs: Docker Postgres running (`docker compose up -d`), .NET SDK, and `npx playwright install chromium` once.

const isCI = !!process.env.CI
const apiPort = 5199
const clientPort = 5174

// A separate database, so tests never touch your development data. DbUp creates it on first start.
const connectionString =
  process.env.E2E_DB ?? 'Host=localhost;Port=5432;Database=holiday_e2e;Username=postgres;Password=dev'

export default defineConfig({
  testDir: './e2e',
  testMatch: '**/*.e2e.ts', // not *.test.ts, so Vitest does not pick these up
  timeout: 30_000,
  fullyParallel: false, // the tests share one database
  workers: 1,
  retries: isCI ? 1 : 0,
  forbidOnly: isCI,
  reporter: isCI ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: `http://localhost:${clientPort}`,
    trace: 'retain-on-failure', // step-by-step recording you can open with `npx playwright show-trace`
    video: 'retain-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: [
    {
      name: 'API',
      command: 'dotnet run --project ../server/BE.Api --no-launch-profile',
      url: `http://localhost:${apiPort}/swagger/v1/swagger.json`,
      reuseExistingServer: false,
      timeout: 180_000, // the first build can take a while
      env: {
        ...process.env,
        ASPNETCORE_URLS: `http://localhost:${apiPort}`,
        ASPNETCORE_ENVIRONMENT: 'Development',
        ConnectionStrings__Db: connectionString,
        Jwt__Key: 'e2e-only-signing-key-not-a-secret-0123456789abcdef',
        Bootstrap__SystemOwnerEmail: e2eOwner.email,
        Bootstrap__SystemOwnerPassword: e2eOwner.password,
        RateLimits__LoginPerMinute: '1000', // the tests log in many times from one address
      },
    },
    {
      name: 'Client',
      command: `npm run dev -- --port ${clientPort} --strictPort`,
      url: `http://localhost:${clientPort}`,
      reuseExistingServer: !isCI,
      env: { ...process.env, API_PROXY_TARGET: `http://localhost:${apiPort}` },
    },
  ],
})
