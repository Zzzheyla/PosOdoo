import { formatMoney } from '../../../domain/money'
import { PdfMessages, SaleMessages } from '../../../resources/messages'
import { ORDER_STATE_LABELS } from '../../resources/stateLabels'
import CashSection from './CashSection'
import CustomerSection from './CustomerSection'
import ErrorAlert from './ErrorAlert'
import FieldError from './FieldError'
import SalePdfDialog from './SalePdfDialog'
import ValidationSummary from './ValidationSummary'
import { useState } from 'react'

export default function CheckoutPanel({ vm }) {
  const { setup, cart, paymentMethodId, setPaymentMethodId, discountCode, setDiscountCode, submit, confirmSale, newSale } = vm
  const session = setup.session
  const submitting = submit.status === 'submitting'
  const [pdfSale, setPdfSale] = useState(null)
  const v = vm.validation

  if (submit.status === 'success') {
    const r = submit.result
    return (
      <section className="card shadow-sm border-success" role="status">
        <div className="card-body text-center">
          <i className="bi bi-check-circle-fill text-success display-5" />
          <h2 className="h5 mt-2">Venta registrada en Odoo</h2>
          <dl className="result-grid text-start mt-3">
            <dt>Orden</dt><dd>{r.orderName}</dd>
            <dt>Referencia</dt><dd>{r.reference}</dd>
            <dt>Estado</dt><dd><span className="badge text-bg-success">{ORDER_STATE_LABELS[r.state] ?? r.state}</span></dd>
            <dt>Cajero</dt><dd>{r.cashierName}</dd>
            <dt>Cliente</dt><dd>{r.customerName}</dd>
            <dt>Subtotal</dt><dd>{formatMoney(r.subtotal)}</dd>
            <dt>IVA</dt><dd>{formatMoney(r.tax)}</dd>
            {r.discountCode && r.discountCode !== 'NINGUNO' && (<><dt>Descuento</dt><dd>{r.discountCode}</dd></>)}
            <dt className="fw-semibold">Total</dt><dd className="fw-bold">{formatMoney(r.total)}</dd>
            <dt>Recibido</dt><dd>{formatMoney(r.amountReceived)}</dd>
          </dl>
          <div className="change-box change-box-lg mt-2"><span>Cambio a entregar</span><strong>{formatMoney(r.change)}</strong></div>
          {r.replayed && <p className="small text-secondary mt-2 mb-0">Esta venta ya estaba registrada; no se creó un duplicado.</p>}
          <button type="button" className="btn btn-outline-primary w-100 mt-3" onClick={() => setPdfSale({ id: r.orderId, name: r.orderName })}>
            <i className="bi bi-printer me-1" />{PdfMessages.Open} / {PdfMessages.Print}
          </button>
          <button type="button" className="btn btn-primary w-100 mt-2" onClick={newSale}>
            <i className="bi bi-plus-lg me-1" />Nueva venta
          </button>
          <SalePdfDialog sale={pdfSale} onClose={() => setPdfSale(null)} />
        </div>
      </section>
    )
  }

  return (
    <section className="card shadow-sm">
      <div className="card-header bg-white"><h2 className="h6 mb-0"><i className="bi bi-cash-coin me-2" />Cobro</h2></div>
      <div className="card-body">
        <CustomerSection vm={vm} disabled={submitting} />

        <div className="row g-2 mb-3">
          <div className="col-6">
            <label htmlFor="payment" className="form-label small fw-semibold">Método de pago</label>
            <select id="payment" className="form-select" value={paymentMethodId ?? ''} disabled={submitting || !session}
              onChange={(e) => setPaymentMethodId(Number(e.target.value))}>
              {(session?.paymentMethods ?? []).map((m) => (
                <option key={m.id} value={m.id}>{m.name}</option>
              ))}
            </select>
            <FieldError messages={v.errorsFor('paymentMethodId')} />
          </div>
          <div className="col-6">
            <label htmlFor="discount" className="form-label small fw-semibold">Descuento</label>
            <select id="discount" className="form-select" value={discountCode} disabled={submitting}
              onChange={(e) => setDiscountCode(e.target.value)}>
              {setup.discounts.map((d) => (
                <option key={d.code} value={d.code} title={d.description}>{d.code === 'NINGUNO' ? 'Sin descuento' : d.code}</option>
              ))}
            </select>
          </div>
        </div>

        {vm.paymentType === 'cash' && (
          <CashSection total={cart.totals.total} cashReceived={vm.cashReceived} setCashReceived={vm.setCashReceived}
            cash={vm.cash} hasDiscount={vm.hasDiscount} disabled={submitting || cart.isEmpty} errors={v.errorsFor('cashReceived')} />
        )}

        {v.submitted && <ValidationSummary title={SaleMessages.SummaryTitle} errors={v.errors} />}
        <ErrorAlert error={submit.error} onRetry={confirmSale} retryLabel="Reintentar la misma venta" />

        <button type="button" className="btn btn-success btn-lg w-100" onClick={confirmSale} disabled={submitting || cart.isEmpty}
          aria-describedby={v.submitted && !v.isValid ? 'sale-blocked' : undefined}>
          {submitting ? (
            <><span className="spinner-border spinner-border-sm me-2" />Registrando en Odoo…</>
          ) : (
            <><i className="bi bi-check2-circle me-2" />Cobrar {formatMoney(cart.totals.total)}</>
          )}
        </button>
        {!v.isValid && !cart.isEmpty && (
          <p id="sale-blocked" className="small text-danger text-center mt-2 mb-0">
            <i className="bi bi-lock me-1" />La venta no se puede guardar mientras haya datos con error.
          </p>
        )}
      </div>
    </section>
  )
}
