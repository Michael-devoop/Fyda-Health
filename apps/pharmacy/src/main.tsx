import { RouterProvider } from '@tanstack/react-router'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import { AppProviders } from './app/providers'
import router from './app/router'
import { USING_MOCKS } from './lib/api-mode'

const rootElement = document.getElementById('root')
if (!rootElement) {
  throw new Error('Root element not found')
}

async function enableMocking() {
  if (!USING_MOCKS) return

  const { worker } = await import('./api/mocks/browser')
  await worker.start({ onUnhandledFrame: 'bypass' })
}

enableMocking()
  .catch((error: unknown) => {
    console.error('Mock API failed to start', error)
  })
  .then(() => {
    createRoot(rootElement).render(
      <StrictMode>
        <AppProviders>
          <RouterProvider router={router} />
        </AppProviders>
      </StrictMode>,
    )
  })
