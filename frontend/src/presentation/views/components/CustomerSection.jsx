import { IDENTIFICATION_LABELS, IdentificationType } from '../../../domain/identification'
import { Limits } from '../../../validation/textRules'
import { applyFilter, filtered, identificationFilter } from '../../inputFilters'
import ErrorAlert from './ErrorAlert'
import FieldError from './FieldError'

/** Cliente: Consumidor Final por defecto, o identificado con cédula, RUC o pasaporte (Ecuador). */
export default function CustomerSection({ vm, disabled }) {
  const { customer, setCustomerMode, updateCustomer, searchCustomer, validation } = vm
  const { lookup } = customer
  const numberFilter = identificationFilter(customer.type)
  const numberErrors = validation.errorsFor('customer.number')
  const nameErrors = validation.errorsFor('customer.name')
  const emailErrors = validation.errorsFor('customer.email')
  const searching = lookup.status === 'searching'
  const identified = customer.mode === 'identified'

  return (
    <fieldset className="mb-3" disabled={disabled}>
      <legend className="form-label small fw-semibold mb-1">Cliente</legend>
      <div className="btn-group w-100 mb-2" role="group">
        <input type="radio" className="btn-check" name="customer-mode" id="cf" checked={!identified} onChange={() => setCustomerMode('final')} />
        <label className="btn btn-sm btn-outline-primary" htmlFor="cf">Consumidor final</label>
        <input type="radio" className="btn-check" name="customer-mode" id="ci" checked={identified} onChange={() => setCustomerMode('identified')} />
        <label className="btn btn-sm btn-outline-primary" htmlFor="ci">Con datos</label>
      </div>

      {identified && (
        <div className="customer-box">
          <div className="input-group input-group-sm">
            <select className="form-select flex-grow-0 w-auto" value={customer.type} aria-label="Tipo de identificación"
              onChange={(e) => {
                const f = identificationFilter(e.target.value)
                updateCustomer({ type: e.target.value, number: applyFilter(f.kind, customer.number, f.max) })
              }}>
              {Object.values(IdentificationType).map((t) => <option key={t} value={t}>{IDENTIFICATION_LABELS[t]}</option>)}
            </select>
            <input className={`form-control ${numberErrors.length ? 'is-invalid' : ''}`} placeholder="Escriba la cédula, RUC o pasaporte"
              value={customer.number} maxLength={numberFilter.max} aria-label="Número de identificación" inputMode={numberFilter.kind === 'digits' ? 'numeric' : 'text'}
              onChange={(e) => {
                const raw = e.target.value
                // Con Cédula o RUC solo hay dígitos: si el cajero teclea una letra, el tipo pasa solo a Pasaporte (letras y números).
                if (customer.type !== IdentificationType.Pasaporte && /\p{L}/u.test(raw)) {
                  const f = identificationFilter(IdentificationType.Pasaporte)
                  updateCustomer({ type: IdentificationType.Pasaporte, number: applyFilter(f.kind, raw, f.max) })
                } else {
                  updateCustomer({ number: applyFilter(numberFilter.kind, raw, numberFilter.max) })
                }
              }} />
            <span className="input-group-text bg-white" aria-live="polite">
              {searching
                ? <span className="spinner-border spinner-border-sm text-secondary" aria-label="Verificando cliente" />
                : <i className={`bi ${lookup.status === 'found' ? 'bi-person-check text-success' : 'bi-search text-secondary'}`} />}
            </span>
          </div>
          <FieldError messages={numberErrors} />
          <FieldError messages={validation.errorsFor('customer.lookup')} />

          {lookup.status === 'found' && (
            <div className="small mt-2 text-success"><i className="bi bi-person-check me-1" />{lookup.found.name}</div>
          )}
          {lookup.status === 'notfound' && (
            <div className="mt-2">
              <div className="small text-secondary mb-1"><i className="bi bi-info-circle me-1" />No está registrado: se creará en Odoo con estos datos.</div>
              <input className={`form-control form-control-sm ${nameErrors.length ? 'is-invalid' : ''}`} placeholder="Nombre completo o razón social"
                value={customer.name} maxLength={Limits.nameMax} aria-label="Nombre del cliente"
                onChange={filtered('name', Limits.nameMax, (name) => updateCustomer({ name }))} />
              <FieldError messages={nameErrors} />
              <input className={`form-control form-control-sm mt-1 ${emailErrors.length ? 'is-invalid' : ''}`} type="text" inputMode="email"
                placeholder="Correo (opcional)" value={customer.email} maxLength={Limits.emailMax} aria-label="Correo del cliente"
                onChange={filtered('email', Limits.emailMax, (email) => updateCustomer({ email }))} />
              <FieldError messages={emailErrors} />
            </div>
          )}
          {!customer.number && (
            <div className="small text-secondary mt-1">El cliente se busca en Odoo en cuanto el número es válido.</div>
          )}
          <ErrorAlert error={lookup.error} className="mt-2 mb-0 py-2 small" onRetry={searchCustomer} />
        </div>
      )}
    </fieldset>
  )
}
