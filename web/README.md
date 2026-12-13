# Fyda Health Web

pnpm workspace containing the Admin, Patient Portal, and Staff apps (`apps/`) plus shared packages (`packages/`).

## Requirements

- Node.js 24+
- pnpm 12.11.2 (`corepack enable`)

## Commands

Run from this `web/` directory:

```bash
pnpm install        # install workspace dependencies
pnpm dev            # start all three apps (Vite)
pnpm lint           # Biome lint
pnpm typecheck      # TypeScript project checks
pnpm test           # Vitest unit tests
pnpm build          # production builds for all apps
pnpm test:e2e       # Playwright smoke + axe accessibility test
```

For end-to-end tests, install the browser once:

```bash
pnpm exec playwright install chromium
```

The apps proxy `/api` to the backend (default `https://localhost:7277`, override with `VITE_API_PROXY`).
