import { useEffect, useState } from 'react'

/** Control de cantidad: botones +/- y campo editable que confirma al salir o con Enter. */
export default function QuantityControl({ value, onChange, disabled, label }) {
  const [draft, setDraft] = useState(String(value))
  useEffect(() => setDraft(String(value)), [value])

  const commit = () => {
    const parsed = Number(draft.replace(',', '.'))
    if (parsed !== value) onChange(parsed)
    setDraft(String(value))
  }

  return (
    <div className="input-group input-group-sm qty-control">
      <button type="button" className="btn btn-outline-secondary" disabled={disabled || value <= 1}
        onClick={() => onChange(value - 1)} aria-label={`Restar una unidad de ${label}`}>
        <i className="bi bi-dash" />
      </button>
      <input type="text" inputMode="decimal" className="form-control text-center" value={draft} disabled={disabled}
        aria-label={`Cantidad de ${label}`}
        onChange={(e) => setDraft(e.target.value)} onBlur={commit}
        onKeyDown={(e) => e.key === 'Enter' && e.currentTarget.blur()} />
      <button type="button" className="btn btn-outline-secondary" disabled={disabled}
        onClick={() => onChange(value + 1)} aria-label={`Sumar una unidad de ${label}`}>
        <i className="bi bi-plus" />
      </button>
    </div>
  )
}
