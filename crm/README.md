# Mercurius CRM

CRM for independent IT professionals. The repository contains a React/TypeScript frontend and an ASP.NET Core 10 API backed by SQLite.

## Run locally

1. Start the API: `dotnet run --project backend/Crm.Api`
2. In another terminal, start the frontend: `cd frontend` then `npm install` and `npm run dev`
3. Open `http://localhost:5173`.

The API listens on `http://localhost:5080`; Vite proxies `/api` requests to it. On startup, the API applies EF Core migrations and enables SQLite WAL mode. It uses a randomly generated development JWT key unless `Jwt:SigningKey` is configured. Set `Jwt__SigningKey` to a stable, private value of at least 32 bytes before deploying; production startup fails without it.

The UI offers both an editable demo workspace (stored in this browser's local storage) and authenticated API mode. In API mode, clients, projects, time entries, invoices, payments, project expenses, project milestones, team assignments, project messages and dashboard activity load from the authenticated SQLite workspace. Supported create/update actions are sent to the API and refreshed from the server.

## API

- `POST /api/auth/register` creates an owner and workspace from a login, first name, last name, password and workspace name; email is not required for registration. Passwords are stored using ASP.NET Identity's password hasher.
- `POST /api/auth/login` accepts a login and password and returns a one-hour JWT. Send it as `Authorization: Bearer <token>`.
- `POST /api/team/invitations` creates a seven-day Manager or Executor invitation; `POST /api/auth/accept-invitation` creates the invited account using the invited email, login, name, password and one-time token.
- Owners can update a non-owner member's login and optionally set a new password with `PATCH /api/team/{id}`, or remove their workspace access with `DELETE /api/team/{id}`. Removal clears project assignments and account details while preserving historical time entries.
- The Chats tab includes a workspace-wide Telegram inbox and project conversations. An Owner configures a bot token; the API validates it and stores it protected with ASP.NET Core Data Protection. Share the registration link shown in Chats; the client enters their name and shares their own phone number with Telegram's contact button. Registration creates or reuses a CRM client by normalized phone number. The inbox conversation is created only after the registered client sends their first text message; its title is the Telegram username when available, and a Manager or Owner can set an optional label. Replies from CRM are delivered through the bot. Existing one-time project links remain supported and also copy incoming messages into the linked project chat.
- The Telegram inbox API is available at `GET /api/telegram/conversations`, `GET/POST /api/telegram/conversations/{id}/messages`, and `PATCH /api/telegram/conversations/{id}/label`. Client phone numbers are optional in CRM and normalized to international format when provided.
- Telegram currently uses long polling, so the API must remain running and the bot must not have a webhook configured. Configure the token in the Chats tab or with `PUT /api/telegram/bot`; never commit it to source control. Keep the ASP.NET Core Data Protection key ring persistent across restarts.
- `/api/clients`, `/api/projects`, `/api/time`, `/api/invoices`, `/api/payments`, `/api/dashboard`, `/api/team` are workspace-scoped. Project team assignments and their rates are available to managers through `/api/projects/{id}/members`.
- Managers can list, filter by date/category, create and delete workspace expenses through `/api/expenses`. An expense may be linked to a project, but must use that project's currency.
- Fixed-price milestones can be listed/created through `/api/projects/{id}/milestones`, marked complete with `PATCH /api/projects/{id}/milestones/{milestoneId}/complete`, and invoiced once with `POST /api/projects/{id}/milestones/{milestoneId}/invoice`.
- Retainer periods are listed at `/api/projects/{id}/retainer-periods`; `POST /api/projects/{id}/retainer-periods/ensure-current` idempotently creates the current calendar month's period and draft invoice if missing.
- Proposals can be listed/created at `/api/proposals`, moved to Sent/Accepted/Declined with `PATCH /api/proposals/{id}/status`, and converted with `POST /api/proposals/{id}/convert`. Only accepted proposals convert; conversion creates one fixed-price project and a milestone for each priced item.
- `GET /api/public/invoices/{token}` provides the limited public view of a sent invoice and records its first view; draft invoices are not publicly accessible.
- Executors only see assigned projects and their own time entries; finance and workspace-wide dashboard data are denied to them.
- Invoice and payment amounts use integer cents. Time entry rates are copied when recorded.
- Project margin is calculated as received invoice payments minus assigned team cost (recorded hours × cost rate) and linked project expenses. Important changes are written to `activity_log`. Invoice public tokens are generated from 32 random bytes.

Run the backend tests with `dotnet test backend/Crm.Tests/Crm.Tests.csproj`; build the frontend with `cd frontend` and `npm run build`.

## Current implementation boundary

This baseline implements the solo hourly workflow, UI authentication and core API synchronization, client/project management, timer, invoice drafts/sending/payments, dashboard metrics, proposals and conversion into fixed-price projects, team invitations, project-member assignment with rates, fixed-price milestones, monthly retainer periods, project chat with Telegram bot delivery, and categorized project expenses with date/category filtering and CSV export. Proposal totals are calculated from rounded line items; conversion is limited to accepted proposals and is idempotent. Milestone amounts cannot exceed the project budget; completing a milestone enables one linked invoice, and its status follows invoice payment. Opening a retainer's Periods tab ensures one current-month period and draft invoice; its hours and payment state are refreshed from time entries and invoice payments. External proposal delivery/public acceptance, PDF/email invoice delivery, backup rotation and other external integrations remain follow-on work.
