import ErrorAlert from './ErrorAlert'

export default function SessionBanner({ setup, onRetry }) {
  if (setup.status === 'loading') {
    return <div className="alert alert-light border small py-2"><span className="spinner-border spinner-border-sm me-2" />Consultando la sesión del punto de venta…</div>
  }
  if (setup.status === 'error') {
    return <ErrorAlert error={setup.error} onRetry={onRetry} retryLabel="Volver a consultar" alwaysRetry />
  }
  return (
    <div className="session-banner small mb-3">
      <i className="bi bi-shop me-2" />
      <strong>{setup.session.configName}</strong>
      <span className="mx-2 text-secondary">·</span>
      Sesión {setup.session.name}
      <span className="badge text-bg-success ms-2">Abierta</span>
    </div>
  )
}
