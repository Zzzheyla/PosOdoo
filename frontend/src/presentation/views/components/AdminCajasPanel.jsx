/** Cajas y quién vende en cada una. Para mover a alguien se usa la pestaña Usuarios. */
export default function AdminCajasPanel({ cajas }) {
  return (
    <>
      <p className="text-secondary small">
        Cada cajero vende en una sola caja. Los clientes y los productos son los mismos en todas.
        Para cambiar a alguien de caja, use la lista de usuarios.
      </p>
      <div className="row g-3">
        {cajas.map((c) => (
          <div className="col-md-6 col-lg-4" key={c.id}>
            <div className="card h-100">
              <div className="card-body">
                <h2 className="h6 mb-2"><i className="bi bi-shop me-2" />{c.name}</h2>
                {c.cashiers.length === 0 ? (
                  <p className="text-secondary small mb-0">Sin cajero asignado.</p>
                ) : (
                  <ul className="list-unstyled mb-0">
                    {c.cashiers.map((n) => <li key={n}><i className="bi bi-person me-1" />{n}</li>)}
                  </ul>
                )}
              </div>
            </div>
          </div>
        ))}
      </div>
    </>
  )
}
