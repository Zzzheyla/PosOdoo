import { describeError } from '../../viewmodels/errorMessages'

export default function ErrorAlert({ error, onRetry, retryLabel = 'Reintentar', className = '', alwaysRetry = false }) {
  if (!error) return null
  const { variant, title, messages, retryable } = describeError(error)
  return (
    <div className={`alert alert-${variant} ${className}`} role="alert">
      <div className="fw-semibold mb-1">
        <i className={`bi ${variant === 'danger' ? 'bi-x-octagon' : 'bi-exclamation-triangle'} me-2`} />
        {title}
      </div>
      {messages.length === 1 ? (
        <div>{messages[0]}</div>
      ) : (
        <ul className="mb-0 ps-3">
          {messages.map((m, i) => (
            <li key={i}>{m}</li>
          ))}
        </ul>
      )}
      {onRetry && (retryable || alwaysRetry) && (
        <button type="button" className="btn btn-sm btn-outline-dark mt-2" onClick={onRetry}>
          <i className="bi bi-arrow-clockwise me-1" />
          {retryLabel}
        </button>
      )}
    </div>
  )
}
