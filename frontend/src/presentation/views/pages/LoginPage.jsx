import { useState } from 'react'
import { Navigate } from 'react-router-dom'
import { useAuth } from '../../viewmodels/AuthContext'
import ErrorAlert from '../components/ErrorAlert'

export default function LoginPage() {
  const { user, login } = useAuth()
  const [form, setForm] = useState({ login: '', password: '' })
  const [state, setState] = useState({ busy: false, error: null })

  if (user) return <Navigate to="/" replace />

  const submit = async (e) => {
    e.preventDefault()
    setState({ busy: true, error: null })
    try {
      await login(form.login, form.password)
    } catch (error) {
      setState({ busy: false, error })
    }
  }

  return (
    <div className="login-wrap">
      <form className="card shadow-sm login-card" onSubmit={submit} noValidate>
        <div className="card-body p-4">
          <div className="text-center mb-4">
            <img src="/favicon.svg" alt="" width="48" height="48" />
            <h1 className="h4 mt-2 mb-0">POS Odoo</h1>
            <p className="text-secondary small mb-0">Ingrese con la cuenta que le asignó el administrador</p>
          </div>
          <ErrorAlert error={state.error} />
          <div className="mb-3">
            <label htmlFor="login" className="form-label">Correo</label>
            <input id="login" type="email" className="form-control" autoComplete="username" value={form.login} maxLength={100}
              onChange={(e) => setForm({ ...form, login: e.target.value })} autoFocus />
          </div>
          <div className="mb-4">
            <label htmlFor="pwd" className="form-label">Contraseña</label>
            <input id="pwd" type="password" className="form-control" autoComplete="current-password" value={form.password} maxLength={200}
              onChange={(e) => setForm({ ...form, password: e.target.value })} />
          </div>
          <button type="submit" className="btn btn-primary w-100" disabled={state.busy}>
            {state.busy ? <span className="spinner-border spinner-border-sm" /> : 'Ingresar'}
          </button>
          <p className="small text-secondary text-center mt-3 mb-0">
            ¿No tiene cuenta? Solicítela al administrador del punto de venta.
          </p>
        </div>
      </form>
    </div>
  )
}
