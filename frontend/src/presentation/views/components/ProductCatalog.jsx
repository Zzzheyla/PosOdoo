import { MAX_BARCODE_LENGTH, MAX_CODE_LENGTH, MAX_NAME_LENGTH, MIN_PARTIAL_SEARCH } from '../../../application/usecases/searchProducts'
import { formatMoney } from '../../../domain/money'
import { sellableStock } from '../../../domain/stock'
import { filtered } from '../../inputFilters'
import ErrorAlert from './ErrorAlert'
import SegmentedControl from './SegmentedControl'

/** Un campo de búsqueda por columna: busca mientras se escribe y solo acepta los caracteres de su campo. */
function SearchField({ id, label, placeholder, value, kind, max, onChange, inputMode }) {
  return (
    <div className="col-12 col-md-4">
      <label htmlFor={id} className="form-label small fw-semibold text-secondary mb-1">{label}</label>
      <input id={id} type="search" className="form-control form-control-sm" placeholder={placeholder} value={value}
        maxLength={max} inputMode={inputMode} autoComplete="off" onChange={filtered(kind, max, onChange)} />
    </div>
  )
}

export default function ProductCatalog({ catalog, search, onSearchField, hasSearch, onClearSearch, onAdd, cart, disabled, onRetry, categories, categoryId, onCategory }) {
  const inCart = (id) => cart.lines.find((l) => l.product.id === id)?.quantity ?? 0

  return (
    <section className="card shadow-sm h-100">
      <div className="card-header bg-white">
        <div className="d-flex align-items-center justify-content-between mb-2">
          <h2 className="h6 mb-0"><i className="bi bi-grid me-2" />Productos</h2>
          <span className="d-flex align-items-center gap-2">
            {catalog.status === 'loading' && <span className="spinner-border spinner-border-sm text-secondary" aria-label="Cargando" />}
            <button type="button" className="btn btn-sm btn-outline-secondary" onClick={onClearSearch} disabled={!hasSearch}>
              <i className="bi bi-eraser me-1" />Limpiar
            </button>
          </span>
        </div>
        <div className="row g-2">
          <SearchField id="s-name" label="Nombre" placeholder="Ej. Cuaderno" value={search.name}
            kind="letters" max={MAX_NAME_LENGTH} onChange={(v) => onSearchField('name', v)} />
          <SearchField id="s-code" label="Código" placeholder="Ej. PROD-001" value={search.code}
            kind="code" max={MAX_CODE_LENGTH} onChange={(v) => onSearchField('code', v)} />
          <SearchField id="s-barcode" label="Código de barras" placeholder="Ej. 7790999" value={search.barcode}
            kind="digits" max={MAX_BARCODE_LENGTH} inputMode="numeric" onChange={(v) => onSearchField('barcode', v)} />
        </div>
        <div className="form-text">
          {`Los resultados se actualizan mientras escribe. Con menos de ${MIN_PARTIAL_SEARCH} caracteres se busca por el inicio del dato.`}
        </div>
        {categories.length > 0 && (
          <div className="mt-2">
            <SegmentedControl name="categoria" label="Filtrar por categoría" value={categoryId} onChange={onCategory}
              options={[{ value: null, label: 'Todas' }, ...categories.map((c) => ({ value: c.id, label: c.name }))]} />
          </div>
        )}
      </div>
      <div className="card-body catalog-body">
        <ErrorAlert error={catalog.error} onRetry={onRetry} alwaysRetry />
        {catalog.status === 'ready' && catalog.products.length === 0 && (
          <p className="text-secondary text-center my-4">No hay productos que coincidan con la búsqueda.</p>
        )}
        <div className="row g-2">
          {catalog.products.map((p) => {
            const qty = inCart(p.id)
            const stock = sellableStock(p)
            const soldOut = stock !== null && stock - qty <= 0
            return (
              <div key={p.id} className="col-12 col-sm-6 col-xl-4">
                <button type="button" className={`product-tile w-100 text-start ${qty ? 'in-cart' : ''}`}
                  disabled={disabled || soldOut} onClick={() => onAdd(p)} aria-label={`Agregar ${p.name}`}>
                  <span className="d-flex justify-content-between align-items-start gap-2">
                    <span className="fw-semibold lh-sm">{p.name}</span>
                    {qty > 0 && <span className="badge rounded-pill text-bg-primary">{qty}</span>}
                  </span>
                  <span className="d-block small text-secondary">{p.code || `ID ${p.id}`}</span>
                  {p.barcode && <span className="d-block small text-secondary">Barras: {p.barcode}</span>}
                  {stock !== null && (
                    <span className={`d-block small ${soldOut ? 'text-danger fw-semibold' : stock <= 5 ? 'text-warning-emphasis' : 'text-secondary'}`}>
                      {stock === 0 ? 'Agotado' : `Stock: ${stock}`}
                    </span>
                  )}
                  <span className="d-flex justify-content-between align-items-end mt-2">
                    <i className="bi bi-plus-circle-fill fs-4 add-icon" />
                    <span className="text-end">
                      <span className="d-block fw-bold">{formatMoney(p.unitPrice)}</span>
                      <span className="small text-secondary">{formatMoney(p.unitPriceWithTax)} con IVA</span>
                    </span>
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
