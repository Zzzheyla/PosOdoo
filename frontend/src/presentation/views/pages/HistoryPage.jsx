import { Link } from 'react-router-dom'
import { formatMoney } from '../../../domain/money'
import { ORDER_STATE_BADGES, ORDER_STATE_LABELS, formatDate } from '../../resources/stateLabels'
import { useSalesHistory } from '../../viewmodels/useSalesHistory'
import ErrorAlert from '../components/ErrorAlert'

export default function HistoryPage() {
  const { status, data, error, page, setPage, totalPages, reload, isManager, cashiers, cashierId, setCashierId } = useSalesHistory(10)

  return (
    <section className="card shadow-sm">
      <div className="card-header bg-white d-flex flex-wrap gap-2 justify-content-between align-items-center">
        <h1 className="h6 mb-0">
          <i className="bi bi-clock-history me-2" />{isManager ? 'Ventas de todos los cajeros' : 'Mis ventas'}
        </h1>
        <div className="d-flex gap-2">
          {isManager && (
            <select className="form-select form-select-sm" value={cashierId} onChange={(e) => setCashierId(e.target.value)}
              aria-label="Filtrar por cajero">
              <option value="">Todos los cajeros</option>
              {cashiers.map((c) => <option key={c.userId} value={c.userId}>{c.name} ({c.role})</option>)}
            </select>
          )}
          <button type="button" className="btn btn-sm btn-outline-secondary text-nowrap" onClick={reload} disabled={status === 'loading'}>
            <i className="bi bi-arrow-clockwise me-1" />Actualizar
          </button>
        </div>
      </div>
      <div className="card-body">
        <ErrorAlert error={error} onRetry={reload} alwaysRetry />
        {status === 'loading' && <div className="text-center py-4"><span className="spinner-border text-secondary" /></div>}
        {status === 'ready' && data.items.length === 0 && <p className="text-secondary text-center my-4">Todavía no hay ventas registradas.</p>}
        {status === 'ready' && data.items.length > 0 && (
          <div className="table-responsive">
            <table className="table table-hover align-middle mb-0">
              <thead>
                <tr>
                  <th>Orden</th><th>Fecha</th>
                  {isManager && <th>Cajero</th>}
                  <th className="d-none d-md-table-cell">Cliente</th>
                  <th>Estado</th><th className="text-end">Total</th><th />
                </tr>
              </thead>
              <tbody>
                {data.items.map((s) => (
                  <tr key={s.id}>
                    <td className="fw-semibold">{s.name}</td>
                    <td className="small">{formatDate(s.dateUtc)}</td>
                    {isManager && <td className="small">{s.cashierName}</td>}
                    <td className="small d-none d-md-table-cell">{s.customerName}</td>
                    <td><span className={`badge ${ORDER_STATE_BADGES[s.state] ?? 'text-bg-secondary'}`}>{ORDER_STATE_LABELS[s.state] ?? s.state}</span></td>
                    <td className="text-end fw-semibold">{formatMoney(s.total)}</td>
                    <td className="text-end"><Link className="btn btn-sm btn-outline-primary" to={`/sales/${s.id}`}>Ver</Link></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
      {status === 'ready' && totalPages > 1 && (
        <div className="card-footer bg-white d-flex justify-content-between align-items-center">
          <button type="button" className="btn btn-sm btn-outline-secondary" disabled={page <= 1} onClick={() => setPage(page - 1)}>Anterior</button>
          <span className="small text-secondary">Página {page} de {totalPages}</span>
          <button type="button" className="btn btn-sm btn-outline-secondary" disabled={page >= totalPages} onClick={() => setPage(page + 1)}>Siguiente</button>
        </div>
      )}
    </section>
  )
}
