import { formatMoney } from '../../../domain/money'
import { ORDER_STATE_LABELS } from '../../resources/stateLabels'
import ErrorAlert from './ErrorAlert'

export default function CheckoutPanel({ vm }) {
  const { setup, cart, paymentMethodId, setPaymentMethodId, discountCode, setDiscountCode, submit, confirmSale, newSale } = vm
  const session = setup.session
  const submitting = submit.status === 'submitting'

  if (submit.status === 'success') {
    const r = submit.result
    return (
      <section className="card shadow-sm border-success">
        <div className="card-body text-center">
          <i className="bi bi-check-circle-fill text-success display-5" />
          <h2 className="h5 mt-2">Venta registrada en Odoo</h2>
          <dl className="result-grid text-start mt-3">
            <dt>Orden</dt><dd>{r.orderName}</dd>
            <dt>Referencia</dt><dd>{r.reference}</dd>
            <dt>Estado</dt><dd><span className="badge text-bg-success">{ORDER_STATE_LABELS[r.state] ?? r.state}</span></dd>
            <dt>Subtotal</dt><dd>{formatMoney(r.subtotal)}</dd>
            <dt>IVA</dt><dd>{formatMoney(r.tax)}</dd>
            <dt>Total cobrado</dt><dd className="fw-bold">{formatMoney(r.total)}</dd>
            {r.discountCode && r.discountCode !== 'NINGUNO' && (<><dt>Descuento</dt><dd>{r.discountCode}</dd></>)}
          </dl>
          {r.replayed && <p className="small text-secondary">Esta venta ya estaba registrada; no se creó un duplicado.</p>}
          <button type="button" className="btn btn-primary w-100 mt-2" onClick={newSale}>
            <i className="bi bi-plus-lg me-1" />Nueva venta
          </button>
        </div>
      </section>
    )
  }

  return (
    <section className="card shadow-sm">
      <div className="card-header bg-white"><h2 className="h6 mb-0"><i className="bi bi-cash-coin me-2" />Cobro</h2></div>
      <div className="card-body">
        <div className="mb-3">
          <label htmlFor="payment" className="form-label small fw-semibold">Método de pago</label>
          <select id="payment" className="form-select" value={paymentMethodId ?? ''} disabled={submitting || !session}
            onChange={(e) => setPaymentMethodId(Number(e.target.value))}>
            {(session?.paymentMethods ?? []).map((m) => (
              <option key={m.id} value={m.id}>{m.name}</option>
            ))}
          </select>
        </div>
        <div className="mb-3">
          <label htmlFor="discount" className="form-label small fw-semibold">Descuento</label>
          <select id="discount" className="form-select" value={discountCode} disabled={submitting}
            onChange={(e) => setDiscountCode(e.target.value)}>
            {setup.discounts.map((d) => (
              <option key={d.code} value={d.code}>{d.code === 'NINGUNO' ? d.description : `${d.code} · ${d.description}`}</option>
            ))}
          </select>
        </div>

        <ErrorAlert error={submit.error} onRetry={confirmSale} retryLabel="Reintentar la misma venta" />

        <button type="button" className="btn btn-success btn-lg w-100" onClick={confirmSale}
          disabled={submitting || cart.isEmpty || !session || !paymentMethodId}>
          {submitting ? (
            <><span className="spinner-border spinner-border-sm me-2" />Registrando en Odoo…</>
          ) : (
            <><i className="bi bi-check2-circle me-2" />Cobrar {formatMoney(cart.totals.total)}</>
          )}
        </button>
      </div>
    </section>
  )
}
