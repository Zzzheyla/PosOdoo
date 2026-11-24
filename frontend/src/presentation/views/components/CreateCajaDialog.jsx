import { useState } from 'react'
import { CAJA_NAME_MAX, cajaNameError } from '../../../application/usecases/administration'
import ErrorAlert from './ErrorAlert'
import FieldError from './FieldError'
import Modal from './Modal'

/** Alta de una caja: Odoo le crea su efectivo propio y se abre sola, lista para asignarle cajeros. */
export default function CreateCajaDialog({ show, onCreate, onClose }) {
  const [name, setName] = useState('')
  const [touched, setTouched] = useState(false)
  const [state, setState] = useState({ busy: false, error: null })
  const error = cajaNameError(name.trim().replace(/\s+/g, ' '))

  const close = () => {
    setName('')
    setTouched(false)
    setState({ busy: false, error: null })
    onClose()
  }
  const submit = async (e) => {
    e?.preventDefault()
    setTouched(true)
    if (error) return
    setState({ busy: true, error: null })
    try {
      await onCreate(name)
      close()
    } catch (err) {
      setState({ busy: false, error: err })
    }
  }

  return (
    <Modal show={show} title="Nueva caja" onClose={close} closeLabel="Cancelar"
      footer={
        <>
          <button type="button" className="btn btn-outline-secondary" onClick={close} disabled={state.busy}>Cancelar</button>
          <button type="button" className="btn btn-primary" onClick={submit} disabled={state.busy}>
            {state.busy ? <span className="spinner-border spinner-border-sm me-1" /> : <i className="bi bi-shop me-1" />}
            Crear caja
          </button>
        </>
      }>
      <form onSubmit={submit} noValidate>
        <ErrorAlert error={state.error} />
        <label htmlFor="nc-name" className="form-label">Nombre de la caja</label>
        <input id="nc-name" className={`form-control ${touched && error ? 'is-invalid' : ''}`} value={name} maxLength={CAJA_NAME_MAX}
          placeholder="Ej. Caja 4" autoComplete="off"
          onChange={(e) => { setTouched(true); setName(e.target.value.replace(/[^\p{L}0-9 ]/gu, '').slice(0, CAJA_NAME_MAX)) }} />
        <FieldError messages={touched && error ? [error] : []} />
        <div className="form-text">Se crea con su propio efectivo y la sesión abierta; después asígnele cajeros en la lista de usuarios.</div>
      </form>
    </Modal>
  )
}
