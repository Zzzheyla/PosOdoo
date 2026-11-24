import { useState } from 'react'
import { Limits } from '../../../validation/textRules'
import { userValidator } from '../../../validation/validators/userValidator'
import { filtered } from '../../inputFilters'
import { useModelValidation } from '../../viewmodels/useModelValidation'
import ErrorAlert from './ErrorAlert'
import FieldError from './FieldError'
import Modal from './Modal'

const empty = { name: '', login: '', password: '', role: 'Cajero', cajaId: '' }

/** Alta de usuario con caja opcional. La ventana solo se cierra con sus botones. */
export default function CreateUserDialog({ show, cajas, onCreate, onClose }) {
  const [form, setForm] = useState(empty)
  const [showPassword, setShowPassword] = useState(false)
  const [state, setState] = useState({ busy: false, error: null })
  const validation = useModelValidation(userValidator, form)

  const change = (field) => (value) => {
    validation.touch(field)
    setForm((f) => ({ ...f, [field]: value }))
  }
  const close = () => {
    setForm(empty)
    setShowPassword(false)
    setState({ busy: false, error: null })
    validation.reset()
    onClose()
  }
  const submit = async (e) => {
    e?.preventDefault()
    if (!validation.validateAll()) return
    setState({ busy: true, error: null })
    try {
      await onCreate(form)
      close()
    } catch (error) {
      setState({ busy: false, error })
    }
  }
  const invalid = (field) => (validation.errorsFor(field).length ? 'is-invalid' : '')

  return (
    <Modal show={show} title="Nuevo usuario" onClose={close} closeLabel="Cancelar"
      footer={
        <>
          <button type="button" className="btn btn-outline-secondary" onClick={close} disabled={state.busy}>Cancelar</button>
          <button type="button" className="btn btn-primary" onClick={submit} disabled={state.busy}>
            {state.busy ? <span className="spinner-border spinner-border-sm me-1" /> : <i className="bi bi-person-plus me-1" />}
            Crear usuario
          </button>
        </>
      }>
      <form onSubmit={submit} noValidate>
        <ErrorAlert error={state.error} />
        <div className="mb-3">
          <label htmlFor="nu-name" className="form-label">Nombre</label>
          <input id="nu-name" className={`form-control ${invalid('name')}`} value={form.name} maxLength={Limits.nameMax}
            autoComplete="off" onChange={filtered('name', Limits.nameMax, change('name'))} />
          <FieldError messages={validation.errorsFor('name')} />
        </div>
        <div className="mb-3">
          <label htmlFor="nu-login" className="form-label">Correo (usuario para entrar)</label>
          <input id="nu-login" inputMode="email" className={`form-control ${invalid('login')}`} value={form.login}
            maxLength={Limits.emailMax} autoComplete="off" onChange={filtered('email', Limits.emailMax, change('login'))} />
          <FieldError messages={validation.errorsFor('login')} />
        </div>
        <div className="mb-3">
          <label htmlFor="nu-pwd" className="form-label">Contraseña</label>
          <div className="input-group">
            <input id="nu-pwd" type={showPassword ? 'text' : 'password'} className={`form-control ${invalid('password')}`}
              value={form.password} maxLength={Limits.passwordMax} autoComplete="new-password"
              onChange={(e) => change('password')(e.target.value.replace(/\s/g, '').slice(0, Limits.passwordMax))} />
            <button type="button" className="btn btn-outline-secondary" onClick={() => setShowPassword((v) => !v)}
              aria-label={showPassword ? 'Ocultar contraseña' : 'Mostrar contraseña'} aria-pressed={showPassword}>
              <i className={`bi ${showPassword ? 'bi-eye-slash' : 'bi-eye'}`} />
            </button>
          </div>
          <div className="form-text">Entre {Limits.passwordMin} y {Limits.passwordMax} caracteres, sin espacios.</div>
          <FieldError messages={validation.errorsFor('password')} />
        </div>
        <div className="row g-3">
          <div className="col-sm-6">
            <label htmlFor="nu-role" className="form-label">Rol</label>
            <select id="nu-role" className="form-select" value={form.role} onChange={(e) => change('role')(e.target.value)}>
              <option value="Cajero">Cajero</option>
              <option value="Administrador">Administrador</option>
            </select>
          </div>
          <div className="col-sm-6">
            <label htmlFor="nu-caja" className="form-label">Caja</label>
            <select id="nu-caja" className="form-select" value={form.cajaId} disabled={form.role !== 'Cajero'}
              onChange={(e) => change('cajaId')(e.target.value)}>
              <option value="">Sin caja por ahora</option>
              {cajas.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
            </select>
          </div>
        </div>
      </form>
    </Modal>
  )
}
