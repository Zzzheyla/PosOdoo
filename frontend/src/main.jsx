import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import 'bootstrap/dist/css/bootstrap.min.css'
import 'bootstrap-icons/font/bootstrap-icons.css'
import './styles.css'
import App from './App'
import { DependencyProvider } from './ioc/DependencyContext'
import { AuthProvider } from './presentation/viewmodels/AuthContext'

createRoot(document.getElementById('root')).render(
  <StrictMode>
    <DependencyProvider>
      <AuthProvider>
        <BrowserRouter>
          <App />
        </BrowserRouter>
      </AuthProvider>
    </DependencyProvider>
  </StrictMode>,
)
