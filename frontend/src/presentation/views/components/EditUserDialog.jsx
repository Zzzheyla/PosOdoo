import { useEffect, useState } from 'react'
import { AdminMessages as M } from '../../../resources/messages'
import { Limits } from '../../../validation/textRules'
import { editUserValidator } from '../../../validation/validators/editUserValidator'
import { filtered } from '../../inputFilters'
import { useModelValidation } from '../../viewmodels/useModelValidation'
import ErrorAlert from './ErrorAlert'
import FieldError from './FieldError'
import Modal from './Modal'

/** Cambia el nombre de un usuario y, si se escribe una contraseña nueva, también la contraseña. El correo no se cambia. */
export default function EditUserDialog({ show, user, onSave, onClose }) {
  const [form, setForm] = useState({ name: '', password: '' })
  const [showPassword, setShowPassword] = useState(false)
  const [state, setState] = useState({ busy: false, error: null })
  const validation = useModelValidation(editUserValidator, form)

  useEffect(() => { if (show && user) setForm({ name: user.name, password: '' }) }, [show, user])

  const change = (field) => (value) => {
    validation.touch(field)
    setForm((f) => ({ ...f, [field]: value }))
  }
  const close = () => {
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
      await onSave(canSetPassword ? form : { ...form, password: '' })
      close()
    } catch (error) {
      setState({ busy: false, error })
    }
  }
  const canSetPassword = user?.role === 'Cajero'
  const invalid = (field) => (validation.errorsFor(field).length ? 'is-invalid' : '')

  return (
    <Modal show={show} title={M.EditTitle} onClose={close} closeLabel="Cancelar"
      footer={
        <>
          <button type="button" className="btn btn-outline-secondary" onClick={close} disabled={state.busy}>Cancelar</button>
          <button type="button" className="btn btn-primary" onClick={submit} disabled={state.busy}>
            {state.busy ? <span className="spinner-border spinner-border-sm me-1" /> : <i className="bi bi-check2 me-1" />}
            Guardar cambios
          </button>
        </>
      }>
      <form onSubmit={submit} noValidate>
        <ErrorAlert error={state.error} />
        <div className="mb-3">
          <label htmlFor="eu-login" className="form-label">Correo</label>
          <input id="eu-login" className="form-control" value={user?.login ?? ''} disabled />
        </div>
        <div className="mb-3">
          <label htmlFor="eu-name" className="form-label">Nombre</label>
          <input id="eu-name" className={`form-control ${invalid('name')}`} value={form.name} maxLength={Limits.nameMax}
            autoComplete="off" onChange={filtered('name', Limits.nameMax, change('name'))} />
          <FieldError messages={validation.errorsFor('name')} />
        </div>
        {canSetPassword ? (
        <div>
          <label htmlFor="eu-pwd" className="form-label">Contraseña nueva <span className="text-secondary">(opcional)</span></label>
          <div className="input-group">
            <input id="eu-pwd" type={showPassword ? 'text' : 'password'} className={`form-control ${invalid('password')}`}
              value={form.password} maxLength={Limits.passwordMax} autoComplete="new-password"
              onChange={(e) => change('password')(e.target.value.replace(/\s/g, '').slice(0, Limits.passwordMax))} />
            <button type="button" className="btn btn-outline-secondary" onClick={() => setShowPassword((v) => !v)}
              aria-label={showPassword ? 'Ocultar contraseña' : 'Mostrar contraseña'} aria-pressed={showPassword}>
              <i className={`bi ${showPassword ? 'bi-eye-slash' : 'bi-eye'}`} />
            </button>
          </div>
          <div className="form-text">{M.PasswordOptional} Entre {Limits.passwordMin} y {Limits.passwordMax} caracteres, sin espacios.</div>
          <FieldError messages={validation.errorsFor('password')} />
        </div>
        ) : (
          <div className="alert alert-secondary small py-2 mb-0">
            <i className="bi bi-info-circle me-1" />Un administrador cambia su propia contraseña desde «Mi perfil».
          </div>
        )}
      </form>
    </Modal>
  )
}
