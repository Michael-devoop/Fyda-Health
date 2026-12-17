import { RouterProvider } from '@tanstack/react-router'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import { AppProviders } from './app/providers'
import router from './app/router'

const rootElement = document.getElementById('root')
if (!rootElement) {
  throw new Error('Root element not found')
}

async function enableMocking() {
  if (!import.meta.env.DEV || import.meta.env.VITE_USE_MSW === 'false') return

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
