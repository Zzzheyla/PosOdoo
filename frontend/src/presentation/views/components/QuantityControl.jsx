import { Limits } from '../../../validation/textRules'
import { applyFilter, blockKeys } from '../../inputFilters'

/**
 * Cantidad de una línea: botones − / + y campo editable.
 * El campo solo acepta dígitos (no deja escribir "-", "e", "." ni ","); si queda vacío o en 0,
 * el aviso aparece debajo, con o sin foco, y la venta no se puede guardar.
 */
export default function QuantityControl({ text, onType, onStep, disabled, label, invalid, describedBy, max = null }) {
  const number = Number(text)
  const valid = /^\d+$/.test(text) && number > 0
  return (
    <div className="input-group input-group-sm qty-control">
      <button type="button" className="btn btn-outline-secondary" disabled={disabled || !valid || number <= 1}
        onClick={() => onStep(number - 1)} aria-label={`Restar una unidad de ${label}`}>
        <i className="bi bi-dash" />
      </button>
      <input type="text" inputMode="numeric" className={`form-control text-end ${invalid ? 'is-invalid' : ''}`} value={text}
        disabled={disabled} maxLength={Limits.quantityDigits} aria-label={`Cantidad de ${label}`} aria-invalid={invalid || undefined}
        aria-describedby={describedBy} onKeyDown={blockKeys('qty')}
        onChange={(e) => onType(applyFilter('qty', e.target.value, Limits.quantityDigits))} />
      <button type="button" className="btn btn-outline-secondary" disabled={disabled || (valid && number >= Limits.quantityMax) || (max !== null && valid && number >= max)}
        onClick={() => onStep(valid ? number + 1 : 1)} aria-label={`Sumar una unidad de ${label}`}>
        <i className="bi bi-plus" />
      </button>
    </div>
  )
}
