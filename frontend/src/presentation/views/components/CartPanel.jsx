import { formatMoney } from '../../../domain/money'
import ErrorAlert from './ErrorAlert'
import QuantityControl from './QuantityControl'

export default function CartPanel({ cart, cartError, onQuantity, onRemove, disabled }) {
  const totals = cart.totals
  return (
    <section className="card shadow-sm">
      <div className="card-header bg-white d-flex justify-content-between align-items-center">
        <h2 className="h6 mb-0"><i className="bi bi-cart3 me-2" />Carrito</h2>
        <span className="small text-secondary">{cart.itemCount} unidades</span>
      </div>
      <div className="card-body p-0">
        {cart.isEmpty ? (
          <p className="text-secondary text-center py-4 mb-0">
            <i className="bi bi-bag d-block fs-2 mb-1" />
            Toque un producto para agregarlo.
          </p>
        ) : (
          <ul className="list-group list-group-flush">
            {cart.lines.map((line) => {
              const amounts = cart.lineAmounts(line)
              return (
                <li key={line.product.id} className="list-group-item">
                  <div className="d-flex justify-content-between gap-2">
                    <div className="min-w-0">
                      <div className="fw-semibold text-truncate">{line.product.name}</div>
                      <div className="small text-secondary">{formatMoney(line.product.unitPrice)} c/u · IVA {line.product.taxRatePercent}%</div>
                    </div>
                    <button type="button" className="btn btn-sm btn-link text-danger p-0" disabled={disabled}
                      onClick={() => onRemove(line.product.id)} aria-label={`Quitar ${line.product.name}`}>
                      <i className="bi bi-trash3" />
                    </button>
                  </div>
                  <div className="d-flex justify-content-between align-items-center mt-2">
                    <QuantityControl value={line.quantity} disabled={disabled} label={line.product.name}
                      onChange={(q) => onQuantity(line.product.id, q)} />
                    <span className="fw-semibold">{formatMoney(amounts.total)}</span>
                  </div>
                </li>
              )
            })}
          </ul>
        )}
        <ErrorAlert error={cartError} className="m-3 mb-0" />
      </div>
      <div className="card-footer bg-white">
        <dl className="totals mb-0">
          <dt>Subtotal</dt><dd>{formatMoney(totals.subtotal)}</dd>
          <dt>IVA</dt><dd>{formatMoney(totals.tax)}</dd>
          <dt className="fs-5">Total provisional</dt><dd className="fs-5 fw-bold">{formatMoney(totals.total)}</dd>
        </dl>
        <p className="small text-secondary mb-0 mt-1">El total definitivo, con descuentos, lo confirma Odoo al cobrar.</p>
      </div>
    </section>
  )
}
