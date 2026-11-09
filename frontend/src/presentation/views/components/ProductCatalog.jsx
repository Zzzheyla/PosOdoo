import { formatMoney } from '../../../domain/money'
import ErrorAlert from './ErrorAlert'

export default function ProductCatalog({ catalog, search, onSearch, onAdd, cart, disabled, onRetry }) {
  const inCart = (id) => cart.lines.find((l) => l.product.id === id)?.quantity ?? 0

  return (
    <section className="card shadow-sm h-100">
      <div className="card-header bg-white">
        <div className="d-flex align-items-center justify-content-between mb-2">
          <h2 className="h6 mb-0"><i className="bi bi-grid me-2" />Productos</h2>
          {catalog.status === 'loading' && <span className="spinner-border spinner-border-sm text-secondary" aria-label="Cargando" />}
        </div>
        <div className="input-group">
          <span className="input-group-text bg-white"><i className="bi bi-search" /></span>
          <input type="search" className="form-control" placeholder="Buscar por nombre, código o código de barras"
            value={search} maxLength={60} onChange={(e) => onSearch(e.target.value)} aria-label="Buscar productos" />
        </div>
      </div>
      <div className="card-body catalog-body">
        <ErrorAlert error={catalog.error} onRetry={onRetry} alwaysRetry />
        {catalog.status === 'ready' && catalog.products.length === 0 && (
          <p className="text-secondary text-center my-4">No hay productos que coincidan con la búsqueda.</p>
        )}
        <div className="row g-2">
          {catalog.products.map((p) => {
            const qty = inCart(p.id)
            return (
              <div key={p.id} className="col-12 col-sm-6 col-xl-4">
                <button type="button" className={`product-tile w-100 text-start ${qty ? 'in-cart' : ''}`}
                  disabled={disabled} onClick={() => onAdd(p)} aria-label={`Agregar ${p.name}`}>
                  <span className="d-flex justify-content-between align-items-start gap-2">
                    <span className="fw-semibold lh-sm">{p.name}</span>
                    {qty > 0 && <span className="badge rounded-pill text-bg-primary">{qty}</span>}
                  </span>
                  <span className="d-block small text-secondary">{p.code || `ID ${p.id}`}</span>
                  <span className="d-flex justify-content-between align-items-end mt-2">
                    <span>
                      <span className="d-block fw-bold">{formatMoney(p.unitPrice)}</span>
                      <span className="small text-secondary">{formatMoney(p.unitPriceWithTax)} con IVA</span>
                    </span>
                    <i className="bi bi-plus-circle-fill fs-4 add-icon" />
                  </span>
                </button>
              </div>
            )
          })}
        </div>
      </div>
    </section>
  )
}
