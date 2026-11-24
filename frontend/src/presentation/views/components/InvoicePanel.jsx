import { useCallback, useEffect, useState } from 'react'
import { useDependencies } from '../../../ioc/DependencyContext'
import {
  INVOICE_ACTIONS, INVOICE_PAYMENT_LABELS, INVOICE_STATE_BADGES, INVOICE_STATE_LABELS,
} from '../../resources/stateLabels'
import ConfirmDialog from './ConfirmDialog'
import ErrorAlert from './ErrorAlert'

/**
 * Factura de una venta: muestra su estado y, al administrador, solo las acciones que Odoo permite en ese estado
 * (borrador: publicar o cancelar; publicada sin pagar: volver a borrador si su caja está cerrada; cancelada: volver a borrador; pagada: ninguna).
 */
export default function InvoicePanel({ saleId, refreshKey }) {
  const { pendingSales } = useDependencies()
  const [invoice, setInvoice] = useState(null)
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)
  const [asking, setAsking] = useState(null)

  const load = useCallback(async () => {
    try {
      setInvoice(await pendingSales.invoiceStatus(saleId))
    } catch (e) {
      setError(e)
    }
  }, [pendingSales, saleId])
  useEffect(() => { load() }, [load, refreshKey])

  const run = async (action) => {
    setAsking(null)
    setBusy(true)
    setError(null)
    try {
      setInvoice(await pendingSales.changeInvoice(saleId, action))
    } catch (e) {
      setError(e)
    } finally {
      setBusy(false)
    }
  }

  if (!invoice?.hasInvoice) return error ? <ErrorAlert error={error} /> : null
  return (
    <div className="border rounded p-3 mb-3 bg-body-tertiary" aria-label="Factura">
      <ErrorAlert error={error} />
      <div className="d-flex flex-wrap justify-content-between align-items-center gap-2">
        <div>
          <i className="bi bi-file-earmark-text me-2" />Factura <strong>{invoice.name}</strong>
          <span className={`badge ms-2 ${INVOICE_STATE_BADGES[invoice.state] ?? 'text-bg-secondary'}`}>
            {INVOICE_STATE_LABELS[invoice.state] ?? invoice.state}
          </span>
          <span className="badge text-bg-light border ms-1">{INVOICE_PAYMENT_LABELS[invoice.paymentState] ?? invoice.paymentState}</span>
        </div>
        <div className="d-flex flex-wrap gap-2">
          {invoice.actions.map((a) => (
            <button key={a} type="button" className={`btn btn-sm btn-outline-${INVOICE_ACTIONS[a].variant}`}
              disabled={busy} onClick={() => setAsking(a)}>
              <i className={`bi ${INVOICE_ACTIONS[a].icon} me-1`} />{INVOICE_ACTIONS[a].label}
            </button>
          ))}
        </div>
      </div>
      {invoice.state === 'posted' && ['not_paid', 'partial'].includes(invoice.paymentState) && !invoice.sessionClosed && (
        <div className="small text-secondary mt-2">
          <i className="bi bi-info-circle me-1" />Para restablecerla a borrador primero hay que cerrar la caja de esta venta (Administración → Cajas).
        </div>
      )}
      {invoice.paymentState === 'paid' && (
        <div className="small text-secondary mt-2">
          <i className="bi bi-lock me-1" />Factura pagada: Odoo no permite cambiarla ni cancelarla. Para corregirla se hace una devolución.
        </div>
      )}
      <ConfirmDialog show={!!asking} title={asking ? INVOICE_ACTIONS[asking].label : ''}
        message={`¿${asking ? INVOICE_ACTIONS[asking].label : ''} la factura ${invoice.name}?`}
        confirmText={asking ? INVOICE_ACTIONS[asking].label : ''} confirmIcon={asking ? INVOICE_ACTIONS[asking].icon : undefined}
        confirmVariant={asking ? INVOICE_ACTIONS[asking].variant : 'primary'} cancelText="Volver"
        onConfirm={() => run(asking)} onCancel={() => setAsking(null)} />
    </div>
  )
}
