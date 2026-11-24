import { useState } from 'react'
import { Link } from 'react-router-dom'
import { AdminMessages as M } from '../../../resources/messages'
import ConfirmDialog from './ConfirmDialog'
import CreateCajaDialog from './CreateCajaDialog'
import ErrorAlert from './ErrorAlert'

/** Cajas y quién vende en cada una. Para mover a alguien se usa la pestaña Usuarios. */
export default function AdminCajasPanel({ vm }) {
  const [creating, setCreating] = useState(false)
  const [deleting, setDeleting] = useState(null)
  const [closing, setClosing] = useState(null)
  return (
    <>
      <div className="d-flex flex-wrap gap-2 align-items-start justify-content-between mb-3">
        <p className="text-secondary small mb-0">
          Cada cajero vende en una sola caja. Los clientes y los productos son los mismos en todas.
          Para cambiar a alguien de caja, use la lista de usuarios.
        </p>
        <button type="button" className="btn btn-primary btn-sm" onClick={() => setCreating(true)}>
          <i className="bi bi-plus-lg me-1" />Nueva caja
        </button>
      </div>
      {vm.notice && (
        <div className={`alert alert-${vm.notice.variant} alert-dismissible py-2 small`} role="status">
          <i className="bi bi-check-circle me-1" />{vm.notice.text}
          <button type="button" className="btn-close" aria-label="Cerrar el aviso" onClick={vm.dismissNotice} />
        </div>
      )}
      <ErrorAlert error={vm.actionError} />
      <div className="row g-3">
        {vm.cajas.map((c) => (
          <div className="col-md-6 col-lg-4" key={c.id}>
            <div className="card h-100">
              <div className="card-body d-flex flex-column gap-2">
                <div className="d-flex justify-content-between align-items-start gap-2 mb-2">
                  <h2 className="h6 mb-0"><i className="bi bi-shop me-2" />{c.name}</h2>
                  <span className={`badge ${c.isOpen ? 'text-bg-success' : 'text-bg-secondary'}`}>
                    <i className={`bi ${c.isOpen ? 'bi-unlock' : 'bi-lock'} me-1`} />{c.isOpen ? 'Abierta' : 'Cerrada'}
                  </span>
                </div>
                {c.cashiers.length === 0 ? (
                  <p className="text-secondary small mb-0">Sin cajero asignado.</p>
                ) : (
                  <ul className="list-unstyled mb-0">
                    {c.cashiers.map((n) => <li key={n}><i className="bi bi-person me-1" />{n}</li>)}
                  </ul>
                )}
                <div className="mt-auto d-flex flex-wrap gap-2">
                  {c.isOpen ? (
                    <button type="button" className="btn btn-sm btn-outline-warning" disabled={vm.busyId === `caja-${c.id}`}
                      onClick={() => setClosing(c)}>
                      {vm.busyId === `caja-${c.id}` ? <span className="spinner-border spinner-border-sm me-1" /> : <i className="bi bi-lock me-1" />}Cerrar caja
                    </button>
                  ) : (
                    <button type="button" className="btn btn-sm btn-outline-success" disabled={vm.busyId === `caja-${c.id}`}
                      onClick={() => vm.openCaja(c)}>
                      {vm.busyId === `caja-${c.id}` ? <span className="spinner-border spinner-border-sm me-1" /> : <i className="bi bi-unlock me-1" />}Abrir caja
                    </button>
                  )}
                  <Link className="btn btn-sm btn-outline-primary" to={`/sales?cajaId=${c.id}`}>
                    <i className="bi bi-receipt me-1" />Ver ventas
                  </Link>
                  <span title={c.cashiers.length > 0 ? M.CajaHasCashiers : undefined}>
                    <button type="button" className="btn btn-sm btn-outline-danger" disabled={c.cashiers.length > 0 || vm.cajas.length <= 1}
                      onClick={() => setDeleting(c)}>
                      <i className="bi bi-trash3 me-1" />Eliminar
                    </button>
                  </span>
                </div>
              </div>
            </div>
          </div>
        ))}
      </div>
      <ConfirmDialog show={!!closing} title={M.ConfirmCloseCajaTitle} message={closing && M.ConfirmCloseCaja(closing.name, closing.cashiers)}
        confirmText="Cerrar caja" confirmIcon="bi-lock" confirmVariant="warning"
        onConfirm={() => { const c = closing; setClosing(null); vm.closeCaja(c) }} onCancel={() => setClosing(null)} />
      <ConfirmDialog show={!!deleting} title={M.ConfirmDeleteCajaTitle} message={deleting && M.ConfirmDeleteCaja(deleting.name)}
        confirmText="Eliminar" onConfirm={() => { const c = deleting; setDeleting(null); vm.deleteCaja(c) }}
        onCancel={() => setDeleting(null)} />
      <CreateCajaDialog show={creating} onCreate={vm.createCaja} onClose={() => setCreating(false)} />
    </>
  )
}
