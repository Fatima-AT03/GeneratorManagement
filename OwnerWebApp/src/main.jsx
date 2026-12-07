import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './styles/theme.css'
import './index.css'
import App from './App.jsx'
import { LanguageProvider } from './context/LanguageContext.jsx'
import { languageMeta } from './i18n/translations.js'
import { restoreSession } from './services/apiClient.js'

restoreSession()

document.documentElement.setAttribute(
  'data-theme',
  localStorage.getItem('theme') || 'light',
)

const bootLanguage = localStorage.getItem('language') || 'en'
document.documentElement.lang = bootLanguage
document.documentElement.dir = languageMeta[bootLanguage]?.dir || 'ltr'

createRoot(document.getElementById('root')).render(
  <StrictMode>
    <LanguageProvider>
      <App />
    </LanguageProvider>
  </StrictMode>,
)
