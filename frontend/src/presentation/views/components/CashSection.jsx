import { formatMoney } from '../../../domain/money'
import { quickCashAmounts } from '../../../domain/payment'

/** Efectivo recibido y cambio (solo para pagos en efectivo). */
export default function CashSection({ total, cashReceived, setCashReceived, cash, hasDiscount, disabled }) {
  const showResult = cashReceived !== ''
  return (
    <div className="mb-3">
      <label htmlFor="cash" className="form-label small fw-semibold">Efectivo recibido</label>
      <div className="input-group">
        <span className="input-group-text">$</span>
        <input id="cash" type="text" inputMode="decimal" className={`form-control ${showResult && !cash.isEnough && !hasDiscount ? 'is-invalid' : ''}`}
          placeholder={`Exacto: ${total.toFixed(2)}`} value={cashReceived} disabled={disabled}
          onChange={(e) => setCashReceived(e.target.value.replace(',', '.').replace(/[^0-9.]/g, ''))}
          aria-describedby="cash-help" />
      </div>
      <div className="d-flex flex-wrap gap-1 mt-2" role="group" aria-label="Montos rápidos">
        {quickCashAmounts(total).map((amount, i) => (
          <button key={amount} type="button" className="btn btn-sm btn-outline-secondary" disabled={disabled || total <= 0}
            onClick={() => setCashReceived(i === 0 ? '' : String(amount))}>
            {i === 0 ? 'Exacto' : `$${amount}`}
          </button>
        ))}
      </div>
      <div id="cash-help" className="mt-2" aria-live="polite">
        {showResult && cash.isEnough && (
          <div className="change-box"><span>Cambio</span><strong>{formatMoney(cash.change)}</strong></div>
        )}
        {showResult && !cash.isEnough && !hasDiscount && (
          <div className="text-danger small"><i className="bi bi-x-circle me-1" />Faltan {formatMoney(cash.missing)}</div>
        )}
        {hasDiscount && showResult && (
          <div className="small text-secondary"><i className="bi bi-info-circle me-1" />Con descuento, el cambio exacto se confirma al cobrar.</div>
        )}
      </div>
    </div>
  )
}
