import { useState } from 'react'
import { ProductAdminMessages as M } from '../../../resources/messages'
import { Limits } from '../../../validation/textRules'
import { filtered } from '../../inputFilters'
import { useAdminProducts } from '../../viewmodels/useAdminProducts'
import ConfirmDialog from './ConfirmDialog'
import CreateProductDialog from './CreateProductDialog'
import ErrorAlert from './ErrorAlert'

const money = new Intl.NumberFormat('es-EC', { style: 'currency', currency: 'USD' })

/** Fila con el stock editable: se escribe la cantidad nueva y se guarda tras confirmar. */
function StockCell({ product, busy, onAsk }) {
  const [value, setValue] = useState('')
  const changed = value !== '' && Number(value) !== product.stock
  return (
    <div className="input-group input-group-sm" style={{ maxWidth: 190 }}>
      <input className="form-control" inputMode="numeric" aria-label={`Nuevo stock de ${product.name}`} placeholder="Nuevo stock"
        value={value} maxLength={6} disabled={busy || !product.storable} autoComplete="off"
        onChange={filtered('digits', 6, setValue)} />
      <button type="button" className="btn btn-outline-primary" disabled={busy || !changed}
        onClick={() => onAsk(product, Number(value), () => setValue(''))}>Guardar</button>
    </div>
  )
}

/** Buscar productos al escribir, crear uno nuevo y ajustar su stock. */
export default function AdminProductsPanel() {
  const vm = useAdminProducts()
  const [creating, setCreating] = useState(false)
  const [pending, setPending] = useState(null)
  const [editing, setEditing] = useState(null)
  const [deleting, setDeleting] = useState(null)

  const ask = (product, quantity, done) => setPending({ product, quantity, done })
  const accept = async () => {
    const { product, quantity, done } = pending
    setPending(null)
    if (await vm.setStock(product, quantity)) done()
  }

  return (
    <>
      <div className="d-flex flex-wrap gap-2 align-items-end mb-3">
        <div className="flex-grow-1" style={{ minWidth: 220, maxWidth: 360 }}>
          <label htmlFor="adp-search" className="form-label small mb-1">Buscar producto</label>
          <div className="input-group input-group-sm">
            <span className="input-group-text"><i className="bi bi-search" /></span>
            <input id="adp-search" className="form-control" value={vm.text} maxLength={Limits.productNameMax} autoComplete="off"
              placeholder="Nombre, código o código de barras" onChange={filtered('search', Limits.productNameMax, vm.setText)} />
            {vm.text && (
              <button type="button" className="btn btn-outline-secondary" aria-label="Borrar la búsqueda" onClick={() => vm.setText('')}>
                <i className="bi bi-x-lg" />
              </button>
            )}
          </div>
        </div>
        <button type="button" className="btn btn-primary btn-sm ms-auto" onClick={() => setCreating(true)}>
          <i className="bi bi-plus-lg me-1" />Nuevo producto
        </button>
      </div>

      {vm.notice && (
        <div className={`alert alert-${vm.notice.variant} alert-dismissible py-2 small`} role="status">
          <i className="bi bi-check-circle me-1" />{vm.notice.text}
          <button type="button" className="btn-close" aria-label="Cerrar el aviso" onClick={vm.dismissNotice} />
        </div>
      )}
      <ErrorAlert error={vm.actionError} />
      {vm.status === 'error' && <ErrorAlert error={vm.error} onRetry={vm.retry} />}
      {vm.status === 'loading' && vm.items.length === 0 && <div className="text-secondary small"><span className="spinner-border spinner-border-sm me-2" />Buscando…</div>}

      {(vm.status === 'ready' || vm.items.length > 0) && (
        <div className={`table-responsive ${vm.status === 'loading' ? 'opacity-50' : ''}`}>
          <table className="table table-sm align-middle">
            <caption className="small text-secondary">
              {vm.items.length} producto{vm.items.length === 1 ? '' : 's'}{vm.items.length >= 50 ? ' (se muestran los primeros 50; escriba para acotar)' : ''}
            </caption>
            <thead><tr><th>Código</th><th>Producto</th><th>Código de barras</th><th className="text-end">Precio sin IVA</th><th className="text-end">Stock</th><th>Ajustar stock</th><th className="text-end">Acciones</th></tr></thead>
            <tbody>
              {vm.items.map((p) => (
                <tr key={p.id}>
                  <td className="text-nowrap">{p.code ?? '—'}</td>
                  <td>{p.name}</td>
                  <td className="text-nowrap small">{p.barcode ?? <span className="text-secondary">—</span>}</td>
                  <td className="text-end">{money.format(p.price)}</td>
                  <td className="text-end">{p.storable ? p.stock : <span className="text-secondary">No controlado</span>}</td>
                  <td><StockCell key={`${p.id}-${p.stock}`} product={p} busy={vm.busyId === p.id} onAsk={ask} /></td>
                  <td className="text-end text-nowrap">
                    <button type="button" className="btn btn-sm btn-outline-secondary me-1" disabled={vm.busyId === p.id}
                      aria-label={`Editar ${p.name}`} title="Editar" onClick={() => setEditing(p)}>
                      <i className="bi bi-pencil" />
                    </button>
                    <button type="button" className="btn btn-sm btn-outline-danger" disabled={vm.busyId === p.id}
                      aria-label={`Eliminar ${p.name}`} title="Eliminar" onClick={() => setDeleting(p)}>
                      <i className="bi bi-trash3" />
                    </button>
                  </td>
                </tr>
              ))}
              {vm.items.length === 0 && (
                <tr><td colSpan={7} className="text-center text-secondary py-4">Ningún producto coincide con «{vm.text.trim()}».</td></tr>
              )}
            </tbody>
          </table>
        </div>
      )}

      <CreateProductDialog show={creating} categories={vm.categories} onCreate={vm.createProduct} onClose={() => setCreating(false)} />
      <CreateProductDialog show={!!editing} product={editing} categories={vm.categories}
        onCreate={(form) => vm.updateProduct(editing, form)} onClose={() => setEditing(null)} />
      <ConfirmDialog show={!!deleting} title={M.ConfirmDeleteTitle} message={deleting && M.ConfirmDelete(deleting.name)}
        confirmText="Eliminar" onConfirm={() => { const p = deleting; setDeleting(null); vm.deleteProduct(p) }}
        onCancel={() => setDeleting(null)} />
      <ConfirmDialog show={!!pending} title={M.ConfirmStockTitle}
        message={pending && M.ConfirmStock(pending.product.name, pending.product.stock, pending.quantity)}
        confirmText="Guardar stock" confirmIcon="bi-check2" confirmVariant="primary"
        onConfirm={accept} onCancel={() => setPending(null)} />
    </>
  )
}
