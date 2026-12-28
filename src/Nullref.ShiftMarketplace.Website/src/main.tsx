import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import { QueryClientProvider } from '@tanstack/react-query'
import App from './App'
import { AuthProvider } from './auth/auth'
import { createQueryClient } from './lib/queryClient'
import { ThemeProvider } from './lib/theme'
import { demoFrozen } from './lib/demoAccounts'
import './index.css'

const client = createQueryClient()

// ?freeze=1 in a demo build: no animations or transitions, so a recording never catches a number mid-change.
if (demoFrozen()) {
  document.documentElement.setAttribute('data-freeze', 'true')
  // The capture scripts wait for this: true once no query is loading.
  const mark = () => {
    ;(window as unknown as { __rq_idle: boolean }).__rq_idle = client.isFetching() === 0
  }
  mark()
  client.getQueryCache().subscribe(mark)
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ThemeProvider>
      <QueryClientProvider client={client}>
        <BrowserRouter>
          <AuthProvider>
            <App />
          </AuthProvider>
        </BrowserRouter>
      </QueryClientProvider>
    </ThemeProvider>
  </StrictMode>,
)
