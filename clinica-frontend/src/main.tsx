import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import './fetchInterceptor.ts'
import App from './App.tsx'
import ToastContainer from './components/ToastNotification'
import LimiteDeErro from './components/LimiteDeErro'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    {/* Último recurso: um erro fora das telas não deixa o portal em branco. */}
    <LimiteDeErro nivel="geral">
      <App />
    </LimiteDeErro>
    <ToastContainer />
  </StrictMode>,
)
