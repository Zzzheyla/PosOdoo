import { useState } from 'react'
import { Navigate } from 'react-router-dom'
import { Limits } from '../../../validation/textRules'
import { loginValidator } from '../../../validation/validators/loginValidator'
import { filtered } from '../../inputFilters'
import { useAuth } from '../../viewmodels/AuthContext'
import { useModelValidation } from '../../viewmodels/useModelValidation'
import ErrorAlert from '../components/ErrorAlert'
import FieldError from '../components/FieldError'

export default function LoginPage() {
  const { user, login, notice } = useAuth()
  const [form, setForm] = useState({ login: '', password: '' })
  const [state, setState] = useState({ busy: false, error: null })
  const validation = useModelValidation(loginValidator, form)

  if (user) return <Navigate to="/" replace />

  const change = (field) => (value) => {
    validation.touch(field)
    setForm((f) => ({ ...f, [field]: value }))
  }

  const submit = async (e) => {
    e.preventDefault()
    if (!validation.validateAll()) return
    setState({ busy: true, error: null })
    try {
      await login(form.login.trim(), form.password)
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
          {notice && !state.error && (
            <div className="alert alert-warning py-2 small" role="alert">
              <i className="bi bi-shield-lock me-1" />{notice}
            </div>
          )}
          <ErrorAlert error={state.error} />
          <div className="mb-3">
            <label htmlFor="login" className="form-label">Correo</label>
            <input id="login" type="text" inputMode="email" autoComplete="username" value={form.login} maxLength={Limits.emailMax}
              className={`form-control ${validation.errorsFor('login').length ? 'is-invalid' : ''}`}
              onChange={filtered('email', Limits.emailMax, change('login'))} autoFocus />
            <FieldError messages={validation.errorsFor('login')} />
          </div>
          <div className="mb-4">
            <label htmlFor="pwd" className="form-label">Contraseña</label>
            <input id="pwd" type="password" autoComplete="current-password" value={form.password} maxLength={Limits.passwordMax}
              className={`form-control ${validation.errorsFor('password').length ? 'is-invalid' : ''}`}
              onChange={(e) => change('password')(e.target.value.slice(0, Limits.passwordMax))} />
            <FieldError messages={validation.errorsFor('password')} />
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
