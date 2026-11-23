/**
 * Filtros de entrada (como data-filter de NorthWind): quitan los caracteres no permitidos MIENTRAS se escribe,
 * así el usuario ni siquiera puede teclear un "-" en la cantidad o letras en una cédula.
 * El valor que queda igual se valida después con las reglas de src/validation.
 */
const patterns = {
  letters: /[^\p{L} ]/gu,
  digits: /[^0-9]/g,
  alphanumeric: /[^A-Za-z0-9]/g,
  email: /[^A-Za-z0-9@._-]/g,
  name: /[^\p{L}0-9 .,&'-]/gu,
  search: /[^\p{L}0-9 .'/-]/gu,
  productName: /[^\p{L}0-9 ]/gu,
  order: /[^\p{L}0-9 /-]/gu,
  code: /[^A-Za-z0-9/_-]/g,
  qty: /[^0-9]/g,
}

/** Devuelve el valor limpio según el tipo de filtro y recortado a maxLength. */
export function applyFilter(kind, value, maxLength) {
  let clean = String(value ?? '')
  if (kind === 'money') {
    // Solo dígitos y un punto decimal (la coma se convierte en punto), con 2 decimales como máximo.
    clean = clean.replace(',', '.').replace(/[^0-9.]/g, '')
    const [integer, ...rest] = clean.split('.')
    clean = rest.length ? `${integer}.${rest.join('').slice(0, 2)}` : integer
  } else if (patterns[kind]) {
    clean = clean.replace(patterns[kind], '')
  }
  if (kind === 'alphanumeric') clean = clean.toUpperCase()
  if (maxLength > 0 && clean.length > maxLength) clean = clean.slice(0, maxLength)
  return clean
}

const blockedKeys = {
  qty: ['e', 'E', '+', '-', '.', ','],
  money: ['e', 'E', '+', '-'],
}

/** onKeyDown que bloquea teclas que nunca son válidas (por ejemplo, el signo menos en la cantidad). */
export function blockKeys(kind) {
  const keys = blockedKeys[kind] ?? []
  return (event) => {
    if (keys.includes(event.key)) event.preventDefault()
  }
}

/** Atajo para inputs controlados: onChange={filtered('digits', 10, setValue)}. */
export function filtered(kind, maxLength, setter) {
  return (event) => setter(applyFilter(kind, event.target.value, maxLength))
}

/** Filtro de la identificación según el tipo: cédula y RUC solo dígitos; pasaporte letras y números. */
export function identificationFilter(type) {
  return type === 'pasaporte' ? { kind: 'alphanumeric', max: 20 } : { kind: 'digits', max: type === 'ruc' ? 13 : 10 }
}
