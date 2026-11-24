import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { PdfMessages } from '../../../resources/messages'
import { formatMoney } from '../../../domain/money'
import { ORDER_STATE_BADGES, ORDER_STATE_LABELS, formatDate } from '../../resources/stateLabels'
import { useDependencies } from '../../../ioc/DependencyContext'
import { useAuth } from '../../viewmodels/AuthContext'
import { Roles } from '../../../application/usecases/authentication'
import { useSaleDetail } from '../../viewmodels/useSalesHistory'
import ConfirmDialog from '../components/ConfirmDialog'
import PayPendingDialog from '../components/PayPendingDialog'
import ErrorAlert from '../components/ErrorAlert'
import InvoicePanel from '../components/InvoicePanel'
import SalePdfDialog from '../components/SalePdfDialog'

export default function SaleDetailPage() {
  const { id } = useParams()
  const { status, data, error, reload } = useSaleDetail(Number(id))
  const { pendingSales, loadSaleSetup } = useDependencies()
  const { user } = useAuth()
  const [invoicing, setInvoicing] = useState(false)
  const [pdfSale, setPdfSale] = useState(null)
  const [paying, setPaying] = useState(null) // { session }
  const [cancelling, setCancelling] = useState(false)
  const [action, setAction] = useState({ busy: false, error: null, notice: null })
  const isPending = status === 'ready' && data.header.state === 'draft'
  const canInvoice = status === 'ready' && user?.role === Roles.Manager && ['paid', 'done'].includes(data.header.state)
  // Descuento total = lo que costaban las líneas sin descuento menos lo que se cobró por ellas.
  const gross = status === 'ready' ? data.lines.reduce((sum, l) => sum + l.unitPrice * l.quantity, 0) : 0
  const discount = status === 'ready' ? Math.round((gross - data.lines.reduce((sum, l) => sum + l.subtotal, 0)) * 100) / 100 : 0
  const percents = status === 'ready' ? [...new Set(data.lines.map((l) => l.discountPercent))] : []
  const uniformPercent = percents.length === 1 && percents[0] > 0 ? percents[0] : null

  const openPay = async () => {
    setAction({ busy: true, error: null, notice: null })
    try {
      const { session } = await loadSaleSetup()
      setPaying({ session })
      setAction({ busy: false, error: null, notice: null })
    } catch (error) {
      setAction({ busy: false, error, notice: null })
    }
  }
  const pay = async (input) => {
    const result = await pendingSales.pay(data.header.id, input)
    setPaying(null)
    setAction({ busy: false, error: null, notice: `Venta cobrada: ${result.orderName}. Cambio a entregar: ${formatMoney(result.change)}.` })
    reload()
  }
  const invoice = async () => {
    setInvoicing(false)
    setAction({ busy: true, error: null, notice: null })
    try {
      const result = await pendingSales.invoice(data.header.id)
      setAction({ busy: false, error: null, notice: `Factura generada: ${result.invoiceName}.` })
      reload()
    } catch (error) {
      setAction({ busy: false, error, notice: null })
    }
  }
  const cancel = async () => {
    setCancelling(false)
    setAction({ busy: true, error: null, notice: null })
    try {
      await pendingSales.cancel(data.header.id)
      setAction({ busy: false, error: null, notice: 'La venta pendiente fue cancelada.' })
      reload()
    } catch (error) {
      setAction({ busy: false, error, notice: null })
    }
  }

  return (
    <section className="card shadow-sm">
      <div className="card-header bg-white d-flex justify-content-between align-items-center">
        <h1 className="h6 mb-0"><i className="bi bi-receipt me-2" />Detalle de venta</h1>
        <div className="d-flex gap-2">
          <button type="button" className="btn btn-sm btn-outline-primary" disabled={status !== 'ready'}
            onClick={() => setPdfSale({ id: data.header.id, name: data.header.name })}>
            <i className="bi bi-file-earmark-pdf me-1" />{PdfMessages.Open} / {PdfMessages.Print}
          </button>
          <Link to="/sales" className="btn btn-sm btn-outline-secondary"><i className="bi bi-arrow-left me-1" />Historial</Link>
        </div>
      </div>
      <div className="card-body">
        <ErrorAlert error={error} />
        <ErrorAlert error={action.error} />
        {action.notice && <div className="alert alert-success py-2" role="status"><i className="bi bi-check-circle me-1" />{action.notice}</div>}
        {status === 'loading' && <div className="text-center py-4"><span className="spinner-border text-secondary" /></div>}
        {status === 'ready' && (
          <>
            <div className="row g-3 mb-3">
              <div className="col-sm-6">
                <div className="h5 mb-1">{data.header.name}</div>
                <div className="small text-secondary">Referencia {data.header.reference} · {data.header.sessionName}</div>
                <div className="small text-secondary">{formatDate(data.header.dateUtc)}</div>
                <div className="small mt-2"><i className="bi bi-person-badge me-1" />Cajero: <strong>{data.header.cashierName}</strong></div>
                <div className="small">
                  <i className="bi bi-person me-1" />Cliente: <strong>{data.header.customerName}</strong>
                  {data.customerIdentification && data.customerIdentification !== '9999999999999' && (
                    <span className="text-secondary"> · {data.customerIdentification}</span>
                  )}
                </div>
              </div>
              <div className="col-sm-6 text-sm-end">
                {isPending && (
                  <div className="d-flex gap-2 justify-content-sm-end mb-2">
                    <button type="button" className="btn btn-success" onClick={openPay} disabled={action.busy}>
                      {action.busy ? <span className="spinner-border spinner-border-sm me-1" /> : <i className="bi bi-cash-coin me-1" />}Cobrar
                    </button>
                    <button type="button" className="btn btn-outline-danger" onClick={() => setCancelling(true)} disabled={action.busy}>
                      <i className="bi bi-x-circle me-1" />Cancelar venta
                    </button>
                  </div>
                )}
                {canInvoice && (
                  <div className="mb-2">
                    <button type="button" className="btn btn-outline-primary" onClick={() => setInvoicing(true)} disabled={action.busy}>
                      {action.busy ? <span className="spinner-border spinner-border-sm me-1" /> : <i className="bi bi-file-earmark-text me-1" />}Generar factura
                    </button>
                  </div>
                )}
                <span className={`badge fs-6 ${ORDER_STATE_BADGES[data.header.state] ?? 'text-bg-secondary'}`}>
                  {ORDER_STATE_LABELS[data.header.state] ?? data.header.state}
                </span>
              </div>
            </div>
            {data.header.state === 'invoiced' && <InvoicePanel saleId={data.header.id} refreshKey={data.header.state} />}
            <div className="table-responsive">
              <table className="table align-middle">
                <thead className="table-light">
                  <tr><th className="text-start">Producto</th><th className="text-end">Cant.</th><th className="text-end">Precio</th><th className="text-end">Desc.</th><th className="text-end">Subtotal</th><th className="text-end">Total</th></tr>
                </thead>
                <tbody>
                  {data.lines.map((l, i) => (
                    <tr key={i}>
                      <td className="text-start">{l.productName}</td>
                      <td className="text-end">{l.quantity}</td>
                      <td className="text-end">{formatMoney(l.unitPrice)}</td>
                      <td className="text-end">{l.discountPercent ? `${l.discountPercent}%` : '—'}</td>
                      <td className="text-end">{formatMoney(l.subtotal)}</td>
                      <td className="text-end fw-semibold">{formatMoney(l.total)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="row justify-content-end">
              <div className="col-sm-6 col-md-4">
                <table className="table table-sm table-borderless mb-0">
                  <tbody>
                    {discount > 0 ? (
                      <>
                        <tr><td className="text-start">Subtotal sin descuento</td><td className="text-end">{formatMoney(gross)}</td></tr>
                        <tr className="text-success">
                          <td className="text-start">Descuento{uniformPercent ? ` (${Number(uniformPercent.toFixed(2))} %)` : ''}</td>
                          <td className="text-end">−{formatMoney(discount)}</td>
                        </tr>
                      </>
                    ) : (
                      <tr><td className="text-start">Subtotal</td><td className="text-end">{formatMoney(data.header.total - data.header.tax)}</td></tr>
                    )}
                    <tr><td className="text-start">IVA</td><td className="text-end">{formatMoney(data.header.tax)}</td></tr>
                    <tr className="fs-5 fw-bold border-top"><td className="text-start">Total</td><td className="text-end">{formatMoney(data.header.total)}</td></tr>
                  </tbody>
                </table>
                {data.payments.length > 0 && <h2 className="h6 mt-3">Pagos</h2>}
                <ul className="list-unstyled small mb-0">
                  {data.payments.map((p, i) => (
                    <li key={i} className="d-flex justify-content-between">
                      <span className="text-start">{p.isChange ? 'Cambio entregado' : `${p.paymentMethod} (recibido)`}</span>
                      <span className="text-end">{formatMoney(Math.abs(p.amount))}</span>
                    </li>
                  ))}
                </ul>
              </div>
            </div>
          </>
        )}
      </div>
      <SalePdfDialog sale={pdfSale} onClose={() => setPdfSale(null)} />
      <PayPendingDialog show={!!paying} total={data?.header.total ?? 0} session={paying?.session} onPay={pay} onClose={() => setPaying(null)} />
      <ConfirmDialog show={invoicing} title="Generar factura"
        message={`¿Generar la factura de la venta ${data?.header.name ?? ''}? Se crea en Odoo a nombre de ${data?.header.customerName ?? 'el cliente'} y la venta pasará a Facturada.`}
        confirmText="Generar factura" confirmIcon="bi-file-earmark-text" confirmVariant="primary" cancelText="Volver"
        onConfirm={invoice} onCancel={() => setInvoicing(false)} />
      <ConfirmDialog show={cancelling} title="Cancelar venta pendiente"
        message={`¿Cancelar la venta ${data?.header.name ?? ''}? Quedará como Cancelada y ya no se podrá cobrar.`}
        confirmText="Cancelar venta" confirmIcon="bi-x-circle" cancelText="Volver"
        onConfirm={cancel} onCancel={() => setCancelling(false)} />
    </section>
  )
}
