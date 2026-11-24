import { Link } from 'react-router-dom'
import { formatMoney } from '../../../domain/money'
import { HistoryMessages as M, PdfMessages } from '../../../resources/messages'
import { Limits } from '../../../validation/textRules'
import { filtered } from '../../inputFilters'
import { ORDER_STATE_BADGES, ORDER_STATE_LABELS, formatDate } from '../../resources/stateLabels'
import { useSalesHistory } from '../../viewmodels/useSalesHistory'
import ErrorAlert from '../components/ErrorAlert'
import SalePdfDialog from '../components/SalePdfDialog'
import SegmentedControl from '../components/SegmentedControl'

const STATE_OPTIONS = [
  { value: null, label: 'Todas' },
  { value: 'draft', label: 'Pendientes' },
  { value: 'paid', label: 'Pagadas' },
  { value: 'done', label: 'Contabilizadas' },
  { value: 'invoiced', label: 'Facturadas' },
  { value: 'cancel', label: 'Canceladas' },
]

const PERIOD_OPTIONS = [
  { value: 'today', label: 'Hoy' },
  { value: '7d', label: '7 días' },
  { value: '30d', label: '30 días' },
  { value: 'all', label: 'Todo' },
]

const numberFormat = new Intl.NumberFormat('es-EC')

/** Campo de un filtro segmentado: busca mientras se escribe y solo acepta los caracteres de su columna. */
function FilterField({ id, label, placeholder, value, kind, max, onChange, className = 'col-md-3' }) {
  return (
    <div className={className}>
      <label htmlFor={id} className="form-label small fw-semibold text-secondary mb-1">{label}</label>
      <input id={id} type="search" className="form-control form-control-sm" placeholder={placeholder} value={value}
        maxLength={max} autoComplete="off" onChange={filtered(kind, max, onChange)} />
    </div>
  )
}

export default function HistoryPage() {
  const vm = useSalesHistory(10)
  const { status, data, error, page, setPage, totalPages, reload, isManager, cashiers, registers, filters, setFilter, hasFilters, clearFilters } = vm
  const loading = status === 'loading'

  return (
    <section className="card shadow-sm">
      <div className="card-header bg-white">
        <div className="d-flex flex-wrap gap-2 justify-content-between align-items-center mb-2">
          <h1 className="h6 mb-0">
            <i className="bi bi-clock-history me-2" />{isManager ? 'Ventas de todas las cajas' : 'Mis ventas'}
          </h1>
          <span className="small text-secondary" aria-live="polite">
            {loading
              ? <span className="spinner-border spinner-border-sm" aria-label="Cargando" />
              : data && (data.totalIsCapped
                ? `Más de ${numberFormat.format(data.totalCount)} ventas`
                : `${numberFormat.format(data.totalCount)} ${data.totalCount === 1 ? 'venta' : 'ventas'}`)}
          </span>
        </div>

        <div className="filters-panel">
          <div className="row g-2 align-items-end">
            <FilterField id="f-number" label="N.º de orden" placeholder="Ej. 000123" value={filters.number}
              kind="digits" max={Limits.orderNumberMax} onChange={(v) => setFilter('number', v)} className="col-md-2" />
            <FilterField id="f-customer" label="Cliente" placeholder="Ej. María López" value={filters.customer}
              kind="letters" max={Limits.searchMax} onChange={(v) => setFilter('customer', v)} className={isManager ? 'col-md-2' : 'col-md-3'} />
            <FilterField id="f-identification" label="Identificación" placeholder="Ej. 1710034065" value={filters.identification}
              kind="alphanumeric" max={Limits.identificationMax} onChange={(v) => setFilter('identification', v)} className={isManager ? 'col-md-2' : 'col-md-3'} />
            {isManager && (
              <div className="col-md-2">
                <label htmlFor="f-register" className="form-label small fw-semibold text-secondary mb-1">Caja</label>
                <select id="f-register" className="form-select form-select-sm" value={filters.registerId}
                  onChange={(e) => setFilter('registerId', e.target.value)}>
                  <option value="">Todas las cajas</option>
                  {registers.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
                </select>
              </div>
            )}
            {isManager && (
              <div className="col-md-2">
                <label htmlFor="f-cashier" className="form-label small fw-semibold text-secondary mb-1">Cajero</label>
                <select id="f-cashier" className="form-select form-select-sm" value={filters.cashierId}
                  onChange={(e) => setFilter('cashierId', e.target.value)}>
                  <option value="">Todos los cajeros</option>
                  {cashiers.map((c) => <option key={c.userId} value={c.userId}>{c.name} ({c.role})</option>)}
                </select>
              </div>
            )}
            <div className="col-md-1 d-grid">
              <button type="button" className="btn btn-sm btn-outline-secondary" disabled={!hasFilters} onClick={clearFilters}>
                {M.Clear}
              </button>
            </div>
          </div>
          <div className="d-flex flex-wrap gap-3 mt-2">
            <SegmentedControl name="estado" label="Filtrar por estado" options={STATE_OPTIONS} value={filters.state}
              onChange={(v) => setFilter('state', v)} />
            <SegmentedControl name="periodo" label="Filtrar por periodo" options={PERIOD_OPTIONS} value={filters.period}
              onChange={(v) => setFilter('period', v)} />
          </div>
          {hasFilters && (
            <div className="mt-2">
              <span className="badge bg-primary-subtle text-primary border border-primary-subtle">{M.FiltersApplied}</span>
            </div>
          )}
        </div>
      </div>
      <div className="card-body">
        <ErrorAlert error={error} onRetry={reload} alwaysRetry />
        {loading && !data && <div className="text-center py-4"><span className="spinner-border text-secondary" /></div>}
        {status === 'ready' && data.items.length === 0 && (
          <p className="text-secondary text-center my-4">{hasFilters ? M.NoResults : M.Empty}</p>
        )}
        {data && data.items.length > 0 && (
          <div className={`table-responsive ${loading ? 'opacity-50' : ''}`}>
            <table className="table table-hover align-middle mb-0">
              <thead className="table-light">
                <tr>
                  <th className="text-start">Orden</th>
                  <th className="text-start">Fecha</th>
                  {isManager && <th className="text-start">Caja</th>}
                  {isManager && <th className="text-start">Cajero</th>}
                  <th className="text-start d-none d-md-table-cell">Cliente</th>
                  <th className="text-start">Estado</th>
                  <th className="text-end">Total</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {data.items.map((s) => (
                  <tr key={s.id}>
                    <td className="text-start fw-semibold">{s.name}</td>
                    <td className="text-start small">{formatDate(s.dateUtc)}</td>
                    {isManager && <td className="text-start small">{s.registerName ?? '—'}</td>}
                    {isManager && <td className="text-start small">{s.cashierName}</td>}
                    <td className="text-start small d-none d-md-table-cell">{s.customerName}</td>
                    <td className="text-start">
                      <span className={`badge ${ORDER_STATE_BADGES[s.state] ?? 'text-bg-secondary'}`}>{ORDER_STATE_LABELS[s.state] ?? s.state}</span>
                    </td>
                    <td className="text-end fw-semibold text-nowrap">{formatMoney(s.total)}</td>
                    <td className="text-end text-nowrap">
                      <button type="button" className="btn btn-sm btn-outline-secondary me-1" title={PdfMessages.Open}
                        aria-label={`${PdfMessages.Open} de ${s.name}`} onClick={() => vm.openPdf(s)}>
                        <i className="bi bi-file-earmark-pdf" />
                      </button>
                      <Link className="btn btn-sm btn-outline-primary" to={`/sales/${s.id}`}>Ver</Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
      {data && totalPages > 1 && (
        <div className="card-footer bg-white d-flex justify-content-between align-items-center">
          <button type="button" className="btn btn-sm btn-outline-secondary" disabled={page <= 1 || loading} onClick={() => setPage(page - 1)}>Anterior</button>
          <span className="small text-secondary">Página {numberFormat.format(page)} de {numberFormat.format(totalPages)}</span>
          <button type="button" className="btn btn-sm btn-outline-secondary" disabled={page >= totalPages || loading} onClick={() => setPage(page + 1)}>Siguiente</button>
        </div>
      )}
      <SalePdfDialog sale={vm.pdfSale} onClose={vm.closePdf} />
    </section>
  )
}
