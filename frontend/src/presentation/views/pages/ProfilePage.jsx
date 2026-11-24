import { useEffect, useState } from 'react'
import { Limits } from '../../../validation/textRules'
import { profileValidator } from '../../../validation/validators/profileValidator'
import { useDependencies } from '../../../ioc/DependencyContext'
import { filtered } from '../../inputFilters'
import { useAuth } from '../../viewmodels/AuthContext'
import { useModelValidation } from '../../viewmodels/useModelValidation'
import ConfirmDialog from '../components/ConfirmDialog'
import ErrorAlert from '../components/ErrorAlert'
import FieldError from '../components/FieldError'

const EMPTY = { name: '', login: '', currentPassword: '', newPassword: '', confirm: '' }

/** Mi perfil: el cajero o el administrador cambia su propio nombre, correo de acceso y contraseña. */
export default function ProfilePage() {
  const { profile } = useDependencies()
  const { user, logoutWithNotice } = useAuth()
  const [form, setForm] = useState(EMPTY)
  const [original, setOriginal] = useState(null)
  const [show, setShow] = useState(false)
  const [confirming, setConfirming] = useState(false)
  const [state, setState] = useState({ loading: true, busy: false, error: null })
  const validation = useModelValidation(profileValidator, form)

  useEffect(() => {
    let alive = true
    profile.get()
      .then((p) => { if (alive) { setOriginal(p); setForm({ ...EMPTY, name: p.name, login: p.login }); setState({ loading: false, busy: false, error: null }) } })
      .catch((error) => { if (alive) setState({ loading: false, busy: false, error }) })
    return () => { alive = false }
  }, [profile])

  const change = (field) => (value) => {
    validation.touch(field)
    setForm((f) => ({ ...f, [field]: value }))
  }
  const invalid = (field) => (validation.errorsFor(field).length ? 'is-invalid' : '')
  const noSpaces = (field) => (e) => change(field)(e.target.value.replace(/\s/g, '').slice(0, Limits.passwordMax))
  const dirty = original && (form.name.trim() !== original.name || form.login.trim().toLowerCase() !== original.login || form.newPassword)

  const ask = (e) => {
    e.preventDefault()
    if (!validation.validateAll()) return
    setConfirming(true)
  }
  const save = async () => {
    setConfirming(false)
    setState((s) => ({ ...s, busy: true, error: null }))
    try {
      await profile.update(form)
      logoutWithNotice('Sus datos se actualizaron. Inicie sesión con su correo y contraseña actuales.')
    } catch (error) {
      setState((s) => ({ ...s, busy: false, error }))
    }
  }

  const eye = (
    <button type="button" className="btn btn-outline-secondary" onClick={() => setShow((v) => !v)}
      aria-label={show ? 'Ocultar contraseñas' : 'Mostrar contraseñas'} aria-pressed={show}>
      <i className={`bi ${show ? 'bi-eye-slash' : 'bi-eye'}`} />
    </button>
  )

  return (
    <div className="row justify-content-center">
      <div className="col-lg-6">
        <h1 className="h4 mb-1"><i className="bi bi-person-gear me-2" />Mi perfil</h1>
        <p className="text-secondary small">
          {user?.role}. Para guardar cualquier cambio debe escribir su contraseña actual. Al guardar se cerrará su sesión.
        </p>
        <ErrorAlert error={state.error} />
        {state.loading ? (
          <div className="text-center py-5"><span className="spinner-border" /></div>
        ) : original && (
          <form className="card shadow-sm" onSubmit={ask} noValidate>
            <div className="card-body">
              <div className="mb-3">
                <label htmlFor="pf-name" className="form-label">Nombre</label>
                <input id="pf-name" className={`form-control ${invalid('name')}`} value={form.name} maxLength={Limits.nameMax}
                  autoComplete="off" onChange={filtered('name', Limits.nameMax, change('name'))} />
                <FieldError messages={validation.errorsFor('name')} />
              </div>
              <div className="mb-3">
                <label htmlFor="pf-login" className="form-label">Correo (usuario de acceso)</label>
                <input id="pf-login" inputMode="email" className={`form-control ${invalid('login')}`} value={form.login}
                  maxLength={Limits.emailMax} autoComplete="off" onChange={filtered('email', Limits.emailMax, change('login'))} />
                <FieldError messages={validation.errorsFor('login')} />
              </div>
              <hr />
              <div className="mb-3">
                <label htmlFor="pf-new" className="form-label">Contraseña nueva <span className="text-secondary">(opcional)</span></label>
                <div className="input-group">
                  <input id="pf-new" type={show ? 'text' : 'password'} className={`form-control ${invalid('newPassword')}`}
                    value={form.newPassword} maxLength={Limits.passwordMax} autoComplete="new-password" onChange={noSpaces('newPassword')} />
                  {eye}
                </div>
                <div className="form-text">Déjela vacía para conservar la actual. Entre {Limits.passwordMin} y {Limits.passwordMax} caracteres, sin espacios.</div>
                <FieldError messages={validation.errorsFor('newPassword')} />
              </div>
              <div className="mb-3">
                <label htmlFor="pf-confirm" className="form-label">Repetir contraseña nueva</label>
                <input id="pf-confirm" type={show ? 'text' : 'password'} className={`form-control ${invalid('confirm')}`}
                  value={form.confirm} maxLength={Limits.passwordMax} autoComplete="new-password" disabled={!form.newPassword}
                  onChange={noSpaces('confirm')} />
                <FieldError messages={validation.errorsFor('confirm')} />
              </div>
              <div className="mb-3">
                <label htmlFor="pf-current" className="form-label">Contraseña actual <span className="text-danger">*</span></label>
                <input id="pf-current" type={show ? 'text' : 'password'} className={`form-control ${invalid('currentPassword')}`}
                  value={form.currentPassword} maxLength={Limits.passwordMax} autoComplete="current-password" onChange={noSpaces('currentPassword')} />
                <FieldError messages={validation.errorsFor('currentPassword')} />
              </div>
              <button type="submit" className="btn btn-primary" disabled={state.busy || !dirty}>
                {state.busy ? <span className="spinner-border spinner-border-sm me-1" /> : <i className="bi bi-check2 me-1" />}
                Guardar cambios
              </button>
            </div>
          </form>
        )}
      </div>
      <ConfirmDialog show={confirming} title="Guardar cambios"
        message="Se cerrará su sesión y deberá iniciar de nuevo con los datos actualizados. ¿Desea continuar?"
        confirmText="Guardar y salir" confirmIcon="bi-check2" confirmVariant="primary" onConfirm={save} onCancel={() => setConfirming(false)} />
    </div>
  )
}
