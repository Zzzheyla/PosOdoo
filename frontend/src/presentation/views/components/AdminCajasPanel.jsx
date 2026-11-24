import { useState } from 'react'
import { Link } from 'react-router-dom'
import CreateCajaDialog from './CreateCajaDialog'

/** Cajas y quién vende en cada una. Para mover a alguien se usa la pestaña Usuarios. */
export default function AdminCajasPanel({ vm }) {
  const [creating, setCreating] = useState(false)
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
      <div className="row g-3">
        {vm.cajas.map((c) => (
          <div className="col-md-6 col-lg-4" key={c.id}>
            <div className="card h-100">
              <div className="card-body d-flex flex-column gap-2">
                <h2 className="h6 mb-2"><i className="bi bi-shop me-2" />{c.name}</h2>
                {c.cashiers.length === 0 ? (
                  <p className="text-secondary small mb-0">Sin cajero asignado.</p>
                ) : (
                  <ul className="list-unstyled mb-0">
                    {c.cashiers.map((n) => <li key={n}><i className="bi bi-person me-1" />{n}</li>)}
                  </ul>
                )}
                <Link className="btn btn-sm btn-outline-primary mt-auto align-self-start" to={`/sales?cajaId=${c.id}`}>
                  <i className="bi bi-receipt me-1" />Ver ventas
                </Link>
              </div>
            </div>
          </div>
        ))}
      </div>
      <CreateCajaDialog show={creating} onCreate={vm.createCaja} onClose={() => setCreating(false)} />
    </>
  )
}
