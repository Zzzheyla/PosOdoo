import { IDENTIFICATION_LABELS, IdentificationType } from '../../../domain/identification'
import ErrorAlert from './ErrorAlert'

/** Cliente: Consumidor Final por defecto, o identificado con cédula, RUC o pasaporte (Ecuador). */
export default function CustomerSection({ vm, disabled }) {
  const { customer, setCustomerMode, updateCustomer, searchCustomer, customerError } = vm
  const { lookup } = customer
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
              onChange={(e) => updateCustomer({ type: e.target.value })}>
              {Object.values(IdentificationType).map((t) => <option key={t} value={t}>{IDENTIFICATION_LABELS[t]}</option>)}
            </select>
            <input className={`form-control ${customerError ? 'is-invalid' : ''}`} placeholder="Número" value={customer.number}
              maxLength={20} aria-label="Número de identificación"
              onChange={(e) => updateCustomer({ number: e.target.value.trim() })}
              onKeyDown={(e) => e.key === 'Enter' && (e.preventDefault(), searchCustomer())} />
            <button type="button" className="btn btn-outline-secondary" onClick={searchCustomer}
              disabled={!!customerError || !customer.number || lookup.status === 'searching'}>
              {lookup.status === 'searching' ? <span className="spinner-border spinner-border-sm" /> : <><i className="bi bi-search me-1" />Buscar</>}
            </button>
          </div>
          {customerError && <div className="text-danger small mt-1"><i className="bi bi-x-circle me-1" />{customerError}</div>}

          {lookup.status === 'found' && (
            <div className="small mt-2 text-success"><i className="bi bi-person-check me-1" />{lookup.found.name}</div>
          )}
          {lookup.status === 'notfound' && (
            <div className="mt-2">
              <div className="small text-secondary mb-1"><i className="bi bi-info-circle me-1" />No está registrado: se creará en Odoo con estos datos.</div>
              <input className="form-control form-control-sm mb-1" placeholder="Nombre completo o razón social" value={customer.name} maxLength={100}
                aria-label="Nombre del cliente" onChange={(e) => updateCustomer({ name: e.target.value })} />
              <input className="form-control form-control-sm" type="email" placeholder="Correo (opcional)" value={customer.email} maxLength={100}
                aria-label="Correo del cliente" onChange={(e) => updateCustomer({ email: e.target.value })} />
            </div>
          )}
          {lookup.status === 'idle' && !customerError && customer.number && (
            <div className="small text-secondary mt-1">Pulse Buscar para verificar el cliente.</div>
          )}
          <ErrorAlert error={lookup.error} className="mt-2 mb-0 py-2 small" />
        </div>
      )}
    </fieldset>
  )
}
