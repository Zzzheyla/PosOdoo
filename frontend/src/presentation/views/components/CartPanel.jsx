import { formatMoney } from '../../../domain/money'
import ErrorAlert from './ErrorAlert'
import FieldError from './FieldError'
import { sellableStock } from '../../../domain/stock'
import QuantityControl from './QuantityControl'

/**
 * Carrito: textos alineados a la izquierda y números a la derecha (para sumar a la vista).
 * Eliminar un producto y limpiar la venta piden confirmación (ver ConfirmDialog en SalePage).
 */
export default function CartPanel({ vm, disabled }) {
  const { cart, cartError, quantityDrafts, validation } = vm
  const q = vm.quote // cotización de la API cuando hay un descuento elegido
  const totals = q
    ? { subtotal: q.gross, discount: q.discountAmount, tax: q.tax, total: q.total }
    : { ...cart.totals, discount: 0 }
  const pct = (n) => `${Number(Number(n).toFixed(2))} %`
  return (
    <section className="card shadow-sm">
      <div className="card-header bg-white d-flex justify-content-between align-items-center">
        <h2 className="h6 mb-0"><i className="bi bi-cart3 me-2" />Carrito</h2>
        <div className="d-flex align-items-center gap-2">
          <span className="small text-secondary">{cart.itemCount} unidades</span>
          <button type="button" className="btn btn-sm btn-outline-secondary" disabled={disabled || cart.isEmpty}
            onClick={vm.requestClear}>
            <i className="bi bi-eraser me-1" />Limpiar
          </button>
        </div>
      </div>
      <div className="card-body p-0">
        {cart.isEmpty ? (
          <p className="text-secondary text-center py-4 mb-0">
            <i className="bi bi-bag d-block fs-2 mb-1" />
            Toque un producto para agregarlo.
          </p>
        ) : (
          <div className="table-responsive">
            <table className="table table-sm cart-table mb-0">
              <thead className="table-light">
                <tr>
                  <th className="text-start ps-3">Producto</th>
                  <th className="text-end">Cantidad</th>
                  <th className="text-end">Total</th>
                  <th className="pe-3"><span className="visually-hidden">Eliminar</span></th>
                </tr>
              </thead>
              <tbody>
                {cart.lines.map((line, index) => {
                  const amounts = cart.lineAmounts(line)
                  const id = line.product.id
                  const quoteLine = q?.lines.find((l) => l.productId === id)
                  const errorId = `qty-error-${id}`
                  const errors = validation.errorsFor(`lines[${index}].quantity`)
                  return (
                    <tr key={id}>
                      <td className="text-start ps-3">
                        <div className="fw-semibold">{line.product.name}</div>
                        <div className="small text-secondary">{formatMoney(line.product.unitPrice)} c/u · IVA {line.product.taxRatePercent}%</div>
                        {quoteLine?.discountPercent > 0 && (
                          <div className="small text-success"><i className="bi bi-tag me-1" />Descuento {pct(quoteLine.discountPercent)} (−{formatMoney(quoteLine.discountAmount)})</div>
                        )}
                        {sellableStock(line.product) !== null && (
                          <div className="small text-secondary">Stock disponible: {sellableStock(line.product)}</div>
                        )}
                      </td>
                      <td className="text-end">
                        <QuantityControl text={quantityDrafts[id] ?? String(line.quantity)} label={line.product.name}
                          disabled={disabled} invalid={errors.length > 0} describedBy={errorId} max={sellableStock(line.product)}
                          onType={(text) => vm.typeQuantity(id, text)} onStep={(q) => vm.changeQuantity(id, q)} />
                        <FieldError id={errorId} messages={errors} />
                      </td>
                      <td className="text-end fw-semibold text-nowrap">{formatMoney((quoteLine ? quoteLine.total : amounts.total))}</td>
                      <td className="text-end pe-3">
                        <button type="button" className="btn btn-sm btn-outline-danger" disabled={disabled}
                          onClick={() => vm.requestRemove(line)} title="Eliminar" aria-label={`Eliminar ${line.product.name}`}>
                          <i className="bi bi-trash3" />
                        </button>
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}
        <ErrorAlert error={cartError} className="m-3 mb-0" />
      </div>
      <div className="card-footer bg-white">
        <table className={`table table-sm table-borderless mb-0 totals-table ${vm.quoteStale ? 'opacity-50' : ''}`} aria-busy={vm.quoteStale}>
          <tbody>
            <tr><td className="text-start">Subtotal</td><td className="text-end">{formatMoney(totals.subtotal)}</td></tr>
            {totals.discount > 0 && (
              <tr className="text-success">
                <td className="text-start">Descuento {q.discountCode}{q.uniformPercent ? ` (${pct(q.uniformPercent)})` : ''}</td>
                <td className="text-end">−{formatMoney(totals.discount)}</td>
              </tr>
            )}
            <tr><td className="text-start">IVA</td><td className="text-end">{formatMoney(totals.tax)}</td></tr>
            <tr className="fs-5 fw-bold border-top"><td className="text-start">{q ? 'Total' : 'Total provisional'}</td><td className="text-end">{formatMoney(totals.total)}</td></tr>
          </tbody>
        </table>
        {q?.discountMessage
          ? <p className="small text-warning-emphasis mb-0 mt-1"><i className="bi bi-info-circle me-1" />{q.discountMessage}</p>
          : <p className="small text-secondary mb-0 mt-1">{q ? 'Descuento calculado con la política elegida.' : 'El total definitivo lo confirma Odoo al cobrar.'}</p>}
      </div>
    </section>
  )
}
