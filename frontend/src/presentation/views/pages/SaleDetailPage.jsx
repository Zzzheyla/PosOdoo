import { Link, useParams } from 'react-router-dom'
import { formatMoney } from '../../../domain/money'
import { ORDER_STATE_BADGES, ORDER_STATE_LABELS, formatDate } from '../../resources/stateLabels'
import { useSaleDetail } from '../../viewmodels/useSalesHistory'
import ErrorAlert from '../components/ErrorAlert'

export default function SaleDetailPage() {
  const { id } = useParams()
  const { status, data, error } = useSaleDetail(Number(id))

  return (
    <section className="card shadow-sm">
      <div className="card-header bg-white d-flex justify-content-between align-items-center">
        <h1 className="h6 mb-0"><i className="bi bi-receipt me-2" />Detalle de venta</h1>
        <Link to="/sales" className="btn btn-sm btn-outline-secondary"><i className="bi bi-arrow-left me-1" />Historial</Link>
      </div>
      <div className="card-body">
        <ErrorAlert error={error} />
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
                <span className={`badge fs-6 ${ORDER_STATE_BADGES[data.header.state] ?? 'text-bg-secondary'}`}>
                  {ORDER_STATE_LABELS[data.header.state] ?? data.header.state}
                </span>
              </div>
            </div>
            <div className="table-responsive">
              <table className="table align-middle">
                <thead>
                  <tr><th>Producto</th><th className="text-end">Cant.</th><th className="text-end">Precio</th><th className="text-end">Desc.</th><th className="text-end">Subtotal</th><th className="text-end">Total</th></tr>
                </thead>
                <tbody>
                  {data.lines.map((l, i) => (
                    <tr key={i}>
                      <td>{l.productName}</td>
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
                <dl className="totals">
                  <dt>Subtotal</dt><dd>{formatMoney(data.header.total - data.header.tax)}</dd>
                  <dt>IVA</dt><dd>{formatMoney(data.header.tax)}</dd>
                  <dt className="fs-5">Total</dt><dd className="fs-5 fw-bold">{formatMoney(data.header.total)}</dd>
                </dl>
                <h2 className="h6 mt-3">Pagos</h2>
                <ul className="list-unstyled small mb-0">
                  {data.payments.map((p, i) => (
                    <li key={i} className="d-flex justify-content-between">
                      <span>{p.isChange ? 'Cambio entregado' : `${p.paymentMethod} (recibido)`}</span>
                      <span>{formatMoney(p.amount)}</span>
                    </li>
                  ))}
                </ul>
              </div>
            </div>
          </>
        )}
      </div>
    </section>
  )
}
