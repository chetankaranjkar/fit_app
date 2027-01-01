# Agent guide — Gym Management

This repo is a **.NET 9 API + React (Vite) client + SQL Server** gym management system.

## Start here

| Document | Why |
|----------|-----|
| [docs/knowledge-base/README.md](docs/knowledge-base/README.md) | **Index** — read docs in order |
| [docs/knowledge-base/APPLICATION_FLOWS.md](docs/knowledge-base/APPLICATION_FLOWS.md) | End-to-end flows, routes, identity model, shared components |
| [docs/knowledge-base/REUSE_AND_CONVENTIONS.md](docs/knowledge-base/REUSE_AND_CONVENTIONS.md) | How to avoid duplicated code |
| [docs/knowledge-base/USER_ROLE_ARCHITECTURE.md](docs/knowledge-base/USER_ROLE_ARCHITECTURE.md) | Roles, Members, Staff, Trainers, provisioning |
| [docs/knowledge-base/SOURCE_CODE_MAP.md](docs/knowledge-base/SOURCE_CODE_MAP.md) | Key file paths |
| [docs/CodeWorkflow.md](docs/CodeWorkflow.md) | HTTP, JWT, permissions middleware |
| [docs/RELEASE_PROCESS.md](docs/RELEASE_PROCESS.md) | UAT → main branch and deploy workflow |
| [docs/NOTIFICATION_WEBHOOKS.md](docs/NOTIFICATION_WEBHOOKS.md) | Membership expiry email/WhatsApp webhooks (ops) |
| [docs/PERFORMANCE_IMPLEMENTATION.md](docs/PERFORMANCE_IMPLEMENTATION.md) | Performance optimizations shipped (paging, summary API, client changes) |

This file is the shared, project-wide source of instructions for Codex and Cursor. Apply it to every task in this repository, including reviews, bug fixes, design changes and feature work. Cursor also loads `.cursor/rules/gym-application-context.mdc` automatically. Keep shared engineering policies here instead of duplicating them in tool-specific rules.

## Run locally

- API: `src/GymManagement.API` (see `appsettings.Development.json` for DB)
- Client: `gym_client/` — `npm run dev`
- Mobile: `cd "mobile app"` then `flutter pub get`, `flutter analyze`, `flutter test` (HTTPS API: `--dart-define=API_BASE_URL=https://uat.tigerfitness.tech`)
- DB migrate: `dotnet ef database update --project src/GymManagement.Infrastructure --startup-project src/GymManagement.API`

## When implementing

1. Read the flow doc section for your module.
2. Reuse existing services/components (see reuse catalog).
3. Update `docs/knowledge-base/APPLICATION_FLOWS.md` if you add or change a user-visible flow.

## Common engineering instructions

### Before making changes

- Inspect the current implementation, relevant knowledge-base sections, existing tests, and working-tree status. Preserve unrelated or uncommitted changes. Do not assume a feature is missing merely because a prompt requests it.
- Trace the complete affected flow (database, API, permissions, web, and mobile where applicable). Reproduce reported bugs when feasible. Identify the underlying cause before changing code.
- Follow the existing architecture and naming conventions: ASP.NET Core 9, EF Core, SQL Server, React/TypeScript/Vite/TanStack Query, and Flutter. Do not introduce a new stack, dependency, schema, service, or component when an existing one can be extended safely.
- Ask before proceeding if a material business rule, destructive operation, or security-sensitive change is ambiguous. Avoid unrelated refactors and scope expansion.

### Backend, data and security

- Keep controllers thin, business logic in services, and use the established DTO, validation, unit-of-work, exception, and dependency-injection patterns. Reuse the identity/provisioning and coach-assignment services described in the knowledge base.
- Enforce authentication, permission codes, record ownership, and applicable gym/organization/branch scope on the server. UI permission checks are not a security boundary. Test both authorized and unauthorized access, including attempts to access another member's data.
- Validate input on the server, protect sensitive and member health data and media, and never expose secrets, tokens, or private files through logs or public URLs. Do not weaken existing authorization or bypass validation to resolve a bug.
- Preserve data and backward compatibility. Make multi-step writes atomic where partial failure could corrupt data; validate before destructive writes. Review EF migrations for data-loss risks, safe backfill, and compatibility. Do not delete or recreate live data as a shortcut.
- Use paging/filtering and efficient queries for large datasets; avoid N+1 queries and unnecessary data retrieval. Keep calculations and business rules consistent across clients.

### Web and mobile experience

- Reuse shared UI components, theme tokens, forms, API services, query keys, navigation, error handling, and Flutter widgets/providers. Do not duplicate production workflows or add mock/hardcoded data in place of working API integration.
- Preserve the established visual identity and dashboard/mobile layouts. Support light/dark themes, responsive layouts, accessible labels, keyboard navigation where applicable, readable contrast, and appropriately sized touch targets.
- Handle loading, empty, error, validation, permission-denied, and success states. Prevent duplicate submissions, refresh affected data after mutations, and verify that saved data is restored correctly on reload.
- For fitness and progress features, distinguish recorded measurements, device estimates, and suggestions; never fabricate metrics or imply medical diagnosis. Respect consent and privacy for progress photos, health records, and connected-device data.

### Verification and release discipline

- Add or update focused tests for changes, including meaningful failure cases and regression tests for bugs. Run relevant existing checks: backend build/tests, frontend type-check/lint/build/tests as available, and Flutter analyze/test for mobile changes. Report commands and actual outcomes; do not claim unrun checks passed.
- Check API compatibility, authorization, persistence after reload, and affected web/mobile paths. For database changes, verify the migration strategy and the impact on existing records.
- Update the relevant knowledge-base documents for changed flows, reusable patterns, and identity/RBAC/schema changes. Update `docs/PRODUCT_BACKLOG.md` when appropriate; distinguish implemented, tested, configured, and released status using evidence.
- Follow `docs/RELEASE_PROCESS.md`. Do not commit, push, deploy, apply migrations against shared/UAT/production databases, or alter live user data unless the user explicitly authorizes the corresponding action. Do not run destructive git commands or overwrite unrelated work.

### Completion report

For implementation tasks, summarize:

1. What was changed and why, including key files.
2. Reused components/services and any API, schema, migration, or permission changes.
3. Tests/checks run and their actual results (including failures or anything not verified).
4. Remaining risks, assumptions, manual/UAT checks, and deployment steps if applicable.

For reviews or planning-only requests, provide evidence-based findings or a plan without modifying application behavior unless requested.
