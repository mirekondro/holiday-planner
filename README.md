# Holiday Planner – Business Esbjerg

A holiday (ferie) planning system for Business Esbjerg under the Danish Holiday Act (weeks 1–5) and the 6th holiday week (KL 05.11). Employees see their balance and apply for holiday, the accountant approves and settles, the system owner manages employees and rules.

## Deployed links

- Client: https://hp-mirekondro-web.fly.dev
- API (Swagger): https://hp-mirekondro-api.fly.dev/swagger

Hosting: Fly.io (API and client, region Frankfurt), Neon PostgreSQL (Frankfurt).
Secrets (database connection string, JWT key, system owner credentials) are stored as Fly.io secrets and are not in the repository.

Logins for trying the deployed system (system owner, accountant, employee) are given in the WISEflow hand-in, not here, because this repository is public. The machines stop when nobody uses them, so the first request after a pause can take a few seconds.

## Current state

All features from the case description and the clarifications (16 Nov) are implemented, tested and deployed. CI is green on `dev` and `main`.

**Employee**

- Balance of both accounts (weeks 1–5 and the 6th week) per earning year, with the date each part expires
- Future balance projection for the next 12 months (chart)
- Holiday request with a live cost preview (hours and days, based on the own work schedule and public holidays) and server-side validation of every rule: notice periods, main holiday window, balance, holiday debt (max 1 week), balance ≥ 0 on 31 August
- Withdraw a pending request, cancel approved holiday that has not started (cancellation request), transfer up to one week to the next holiday year (transfer request)
- Shared calendar with everyone's planned holiday

**Accountant**

- Approval queue for holiday, cancellation and transfer requests, with the balance before and after; approve/decline with a comment
- Balance overview of all employees with warnings (holiday that must be taken soon, payout soon, holiday debt)
- Employer cancellation of approved holiday, illness before/during holiday (holiday obstacle)
- Settlement of holiday that was not taken: the 5th week is flagged for payout, the first four weeks are reported to the holiday fund, the 6th week is paid out; when an employment ends, all remaining hours are flagged for payout (time only, no money)
- Work schedule changes; the remaining balance is converted so the number of days stays the same

**System owner**

- Employees, logins (incl. the one accountant login), public holidays and company days off (Danish holidays generated per year)
- Rule parameters with effective-from dates and presets (KL 05.11 / Ferieloven minimum, chosen in the admin page); a change never affects a year that has already started

**How balances are calculated**
Accrual is calculated, not stored (185 h / 37 h per year for full time, proportional for part time, partial months as days/30). Everything else (usage, cancellations, transfers, conversions, payouts) is an append-only ledger, so the history is never changed. Hours are used from the earning year that expires first.

### Known bugs and limitations

- **Illness + cancellation of the same holiday:** if illness before the holiday has already returned some days and the holiday is then cancelled, the cancellation returns all hours the holiday used, so the replaced days are returned twice. The cancellation should subtract what the illness already returned.
- **Time zone:** "today" is the server's local time. Fly.io runs in UTC, so between midnight and 01:00 Danish time the server still uses the previous day (e.g. for notice periods).
- **Schedule changes far in the future:** the balance is converted when the change is entered, not on the day it starts.
- **Session length:** the JWT is valid for 60 minutes and there is no refresh token, so the user has to log in again after an hour.
- **Integration tests need Docker** (Testcontainers); without Docker only the domain and client tests run locally (CI runs everything).

## Tech stack and architecture

| Part         | Technology                                                                                                                                       |
| ------------ | ------------------------------------------------------------------------------------------------------------------------------------------------ |
| Client       | React 19 + TypeScript (Vite), React Router, API client generated from the OpenAPI document with `swagger-typescript-api`                         |
| Server       | .NET 10 Web API, Linq2db, DbUp migrations, NSwag (OpenAPI/Swagger), JWT authentication with named authorization policies, server-side validation |
| Database     | PostgreSQL (Neon in the cloud, Docker locally), GUID primary keys                                                                                |
| Tests        | xUnit, Testcontainers, Vitest, Playwright                                                                                                        |
| CI / hosting | GitHub Actions, Fly.io (API in Docker, client as static files behind nginx)                                                                      |

The server is split into three projects:

- `BE.Domain` – all holiday rules as pure C# (no database, no HTTP), so they can be unit tested with the numbers from the case.
- `BE.Infrastructure` – database entities, queries and SQL migrations (`Migrations/*.sql`, run automatically on start-up).
- `BE.Api` – controllers, request/response contracts and authorization. Controllers load data, call the domain and save the result.

The data model is in [`docs/erd.md`](docs/erd.md).

## Running locally

```bash
docker compose up -d
cd server/BE.Api
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)"
dotnet user-secrets set "Bootstrap:SystemOwnerEmail" "owner@businessesbjerg.com"
dotnet user-secrets set "Bootstrap:SystemOwnerPassword" "<at least 12 characters>"
dotnet run
```

In a second terminal:

```bash
cd client
npm install
npm run dev
SEED_OWNER_PASSWORD="<the owner password>" npm run seed
```

The client runs on http://localhost:5173 and the API on http://localhost:5102 (Swagger at `/swagger`). The seed script creates demo employees, holiday requests and the accountant login through the real API. After an API change, `npm run gen:api` regenerates the typed client from the running API.

## Authorization policies

Users log in with email + password (`POST /api/auth/login`) and get a JWT (valid 60 min) that the client sends as `Authorization: Bearer <token>`. Every endpoint requires a valid token unless it is explicitly marked `[AllowAnonymous]` (secure by default – fallback policy in `server/BE.Api/Auth/Policies.cs`).

### Roles

| Role            | Who                                                        | Accounts                                                |
| --------------- | ---------------------------------------------------------- | ------------------------------------------------------- |
| **Employee**    | Every person in the organisation (`x@businessesbjerg.com`) | one per employee, linked to the employee record         |
| **Accountant**  | Approves / declines requests                               | exactly one, separate login (not linked to an employee) |
| **SystemOwner** | Administers the system                                     | exactly one, separate login (not linked to an employee) |

The accountant is also an employee and logs in with their _employee_ account to apply for their own holiday.

### Who can access what

| Action                                                                                   | Anonymous |   Employee    | Accountant | SystemOwner | Policy                                         |
| ---------------------------------------------------------------------------------------- | :-------: | :-----------: | :--------: | :---------: | ---------------------------------------------- |
| Log in                                                                                   |    ✅     |      ✅       |     ✅     |     ✅      | `[AllowAnonymous]` + rate limit (5/min per IP) |
| See own account (`GET /api/auth/me`)                                                     |    ❌     |      ✅       |     ✅     |     ✅      | authenticated                                  |
| See employees, calendar, rule parameters and presets                                     |    ❌     |      ✅       |     ✅     |     ✅      | authenticated                                  |
| Own balance and projection (`/api/balances/me`)                                          |    ❌     | ✅ (own only) |     ❌     |     ❌      | `Employee`                                     |
| Apply for holiday, cancel approved holiday, transfer (`/api/holiday-requests`)           |    ❌     | ✅ (own only) |     ❌     |     ❌      | `Employee`                                     |
| Approve / decline requests (`/api/approvals`)                                            |    ❌     |      ❌       |     ✅     |     ❌      | `Accountant`                                   |
| Employer cancellation, illness (`/api/employer-cancellations`, `/api/holiday-obstacles`) |    ❌     |      ❌       |     ✅     |     ❌      | `Accountant`                                   |
| Payout and holiday fund settlement (`/api/settlements`)                                  |    ❌     |      ❌       |     ✅     |     ❌      | `Accountant`                                   |
| Balance of any employee and the overview (`/api/balances/{id}`, `/overview`)             |    ❌     |      ❌       |     ✅     |     ✅      | `ViewAllBalances`                              |
| Edit work schedules                                                                      |    ❌     |      ❌       |     ✅     |     ✅      | `ManageSchedules`                              |
| Create, edit and end employees                                                           |    ❌     |      ❌       |     ❌     |     ✅      | `SystemOwner`                                  |
| Create and list users (`/api/users`)                                                     |    ❌     |      ❌       |     ❌     |     ✅      | `SystemOwner`                                  |
| Public holidays, rule parameters, presets (`/api/days-off`, `/api/rules`)                |    ❌     |      ❌       |     ❌     |     ✅      | `SystemOwner`                                  |

"Own only" is checked on the server from the `employee_id` claim in the token: an employee can never read or change another employee's data (another employee's request returns 404). The client hides pages a role cannot use, but the API checks every request again.

### How passwords and secrets are handled

- Passwords are hashed with ASP.NET Core Identity's `PasswordHasher` (PBKDF2-HMAC-SHA512, 100 000 iterations, random salt per password). Plain passwords are never stored or logged.
- Password policy: 12–128 characters (length instead of forced character classes, NIST SP 800-63B).
- Login gives the same error for an unknown email and a wrong password, and takes the same time, so it does not reveal which accounts exist.
- Database rules back up the code: unique email, only `@businessesbjerg.com`, at most one Accountant and one SystemOwner (`0003_app_user.sql`).
- No secrets in git. The JWT signing key and the first system owner come from user-secrets locally and environment variables in the cloud:

```bash
cd server/BE.Api
dotnet user-secrets set "Jwt:Key" "<random string, at least 32 characters>"
dotnet user-secrets set "Bootstrap:SystemOwnerEmail" "owner@businessesbjerg.com"
dotnet user-secrets set "Bootstrap:SystemOwnerPassword" "<at least 12 characters>"
```

In the cloud the same keys are environment variables: `Jwt__Key`, `Bootstrap__SystemOwnerEmail`, `Bootstrap__SystemOwnerPassword`. The system owner is only created when no system owner exists yet.

## Testing strategy

| Level             | Tool                                                                          | What                                                                                                                                                                                                    | Count                      |
| ----------------- | ----------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------- |
| Unit (domain)     | xUnit                                                                         | All holiday rules as pure functions: accrual, holiday years, cost in hours, request validation, consumption order, cancellation, transfer, schedule conversion, settlement, rule parameters and presets | 138 tests (+ theory cases) |
| Integration (API) | xUnit, `WebApplicationFactory`, Testcontainers (real PostgreSQL 16 in Docker) | Every endpoint through HTTP with real migrations: status codes, validation errors, authorization (401/403/404 for every role), ledger effects                                                           | 110 tests                  |
| Unit (client)     | Vitest                                                                        | Pure helpers: formatting, days/hours, access rules, problem details, calendar, approvals, settlement                                                                                                    | 75 tests                   |
| End-to-end        | Playwright                                                                    | Login, roles and navigation, employees, days off in a real browser against the running API                                                                                                              | 6 tests                    |

**TDD / test-last.** The domain core was written test-first: the expected numbers come from the case (185.00 h per year, 15.42 h per month, part time, start in the middle of a month, leaving, holiday debt, 31 August), the test was written first and the implementation made it pass. API endpoints and the client were mostly test-last: the endpoint was built, then integration tests covered the success path, every validation error and every role.

**CI.** GitHub Actions runs the server tests, the client tests and build, and the E2E tests on every push and pull request to `dev` and `main`. Both branches are protected: a pull request, one approving review and green checks are required.

## GitHub Project progression

We worked with a Kanban board (Todo → In progress → Done), a branch and a pull request per issue into `dev`, a review by the other group member, and `dev` merged into `main` at the end.

### Start (17 Nov 2026)

![Board at the start](docs/board/01-start.png)

### Halfway (1 Dec 2026)

![Board halfway](docs/board/02-halfway.png)

### End (16 Dec 2026)

![Board at the end](docs/board/03-end.png)

## Sustainability (Lighthouse)

We measured the deployed client (`/login` on https://hp-mirekondro-web.fly.dev) with Lighthouse in Microsoft Edge DevTools, in an incognito window, and kept the second run of each measurement. "Before" was measured on 6 Dec 2026, "after" on 14 Dec 2026, after the fixes below were deployed.

|                  | Performance | Accessibility | Best Practices | SEO |
| ---------------- | ----------- | ------------- | -------------- | --- |
| Desktop – before | 99          | 91            | 100            | 82  |
| Desktop – after  | 100         | 100           | 100            | 100 |
| Mobile – before  | 100         | 91            | 100            | 82  |
| Mobile – after   | 100         | 100           | 100            | 100 |

|         | Before                                                           | After                                                          |
| ------- | ---------------------------------------------------------------- | -------------------------------------------------------------- |
| Desktop | ![Lighthouse desktop before](docs/lighthouse/before-desktop.png) | ![Lighthouse desktop after](docs/lighthouse/after-desktop.png) |
| Mobile  | ![Lighthouse mobile before](docs/lighthouse/before-mobile.png)   | ![Lighthouse mobile after](docs/lighthouse/after-mobile.png)   |

What we changed:

- **Pages load only when they are opened** (`React.lazy` + `Suspense`). The first visit downloads less JavaScript: the initial bundle went from 348 KB to 322 KB (107 KB → 101 KB gzipped). Since then the app has gained several pages (balances, rules, cancellations, illness), but the initial download is still about the same (326 KB), because the new pages are only fetched by the users who open them. Less data transferred means less energy used on the network and on the device.
- **Contrast** – text colours that failed WCAG AA (4.5:1) were darkened, and in dark mode the text on purple buttons is now dark instead of white (it was 2.64:1). This was the remaining Accessibility issue, and it only showed up when Lighthouse ran in dark mode.
- **SEO** – added a `meta description` and a `theme-color`, and a valid `robots.txt` (before, the server answered `/robots.txt` with the app's HTML page, which Lighthouse reports as an invalid file).
- **Hosting** – nginx serves the client gzipped and caches the hashed JavaScript/CSS files for a year, the balance chart is plain SVG instead of a chart library, and the Fly.io machines stop when nobody uses the system, so the server uses no energy while idle.

The app also follows the operating system's dark mode (`prefers-color-scheme`), which saves power on OLED screens. That is why we check both themes.

## Further work

- **Fix the known bugs** listed under _Current state_ (illness + cancellation, time zone, refresh token).
- **More presets:** "Ferieloven + feriefridage" needs other earning periods than the two we model.
- **Money:** only hours are tracked; salary, holiday supplement (1 % + 1.48 %) and payout amounts are left to payroll.
- **Automatic settlement:** today the accountant records expiry and payout; a scheduled job could do it on 1 January and 1 May.
- **Notifications:** e-mail to the accountant about new requests and to the employee about decisions (not required by the case).
- **Rule parameters in more places:** earning and usage periods (1 Sep / 31 Dec / 30 Apr) are still fixed in code; only the amounts, notice periods, main holiday window and holiday debt are parameters.
- **More E2E tests:** the full flow request → approval → balance is covered by integration tests, but not yet in a real browser.

## AI disclosure

| Area            | How AI was used                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             |
| --------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Brainstorming   | Yes. Claude was used to plan the work split between group members, to explain the Danish holiday law rules in the case and to discuss design decisions (append-only ledger, calculated accrual, where presets live).                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                        |
| Generated files | `scripts/setup-github.sh`, `scripts/create-issues.sh`, `scripts/update-issues.sh`, `.github/workflows/ci.yml`. Authentication/authorization (`server/BE.Api/Auth/*`, `AuthController`, `UsersController`, `Contracts/AuthContracts.cs`, `BE.Domain/Users/*`, `0003_app_user.sql` and their tests). The holiday domain and its tests (`server/BE.Domain/Holiday/*`, `server/BE.Domain/Rules/*`), the request, approval, balance, rule, settlement and transfer endpoints and their integration tests, the client pages My holiday, Approvals, the settlement panel and the accountant login, and the deployment files (`Dockerfile`s, `fly.toml`, `nginx.conf`). The code was generated in small steps per issue; we reviewed it, ran the tests, tried it in the browser and can explain it. |
| Generated text  | Yes. The GitHub issues, labels and milestones (created by `scripts/create-issues.sh`, updated by `scripts/update-issues.sh` after the 16 Nov clarifications) were generated by Claude and reviewed by us. The names and email addresses of the demo employees in the seed data (`client/scripts/seed.ts`) are made up by Claude and do not belong to real people. Drafts of the README sections were written with Claude and edited by us.                                                                                                                                                                                                                                                                                                                                                  |
| Feedback        | Yes. We used Claude as a reviewer: we gave it build errors, failing tests and merge conflicts and asked what was wrong, asked it to check our code, and to look for edge cases in the holiday rules (e.g. a rule change in the middle of an earning year, two accountants approving the same request at once).                                                                                                                                                                                                                                                                                                                                                                                                                                                                              |
| Debugging       | Claude helped with merge conflicts (generated `Api.ts`), Docker/Testcontainers problems, Fly.io and Neon deployment errors and CORS.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                        |

**Reflection.** AI saved us a lot of time on repetitive code, CI and deployment, and it helped us understand the holiday rules well enough to turn them into tests. It is most useful when we already know what we want and give it small, clear tasks. We still read, tested and understood every change.
