/** Resumen de todos los errores al intentar guardar (como <ValidationSummary /> de NorthWind). */
export default function ValidationSummary({ title, errors }) {
  if (!errors?.length) return null
  const unique = [...new Set(errors.map((e) => e.message))]
  return (
    <div className="alert alert-warning py-2" role="alert">
      <div className="fw-semibold mb-1"><i className="bi bi-exclamation-triangle me-1" />{title}</div>
      <ul className="mb-0 ps-3 small">
        {unique.map((m) => <li key={m}>{m}</li>)}
      </ul>
    </div>
  )
}
