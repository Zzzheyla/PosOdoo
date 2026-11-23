/**
 * Identificación del comprador en Ecuador (mismas reglas que el backend).
 * Se valida en el navegador para avisar al cajero de inmediato; la API vuelve a validar.
 */
export const IdentificationType = Object.freeze({
  Cedula: 'cedula',
  Ruc: 'ruc',
  Pasaporte: 'pasaporte',
})

export const IDENTIFICATION_LABELS = {
  [IdentificationType.Cedula]: 'Cédula',
  [IdentificationType.Ruc]: 'RUC',
  [IdentificationType.Pasaporte]: 'Pasaporte',
}

export const FINAL_CONSUMER = '9999999999999'

const onlyDigits = (v) => /^\d+$/.test(v)
const validProvince = (v) => {
  const p = Number(v.slice(0, 2))
  return (p >= 1 && p <= 24) || p === 30
}

function cedulaCheckDigit(v) {
  let sum = 0
  for (let i = 0; i < 9; i++) {
    let product = Number(v[i]) * (i % 2 === 0 ? 2 : 1)
    if (product > 9) product -= 9
    sum += product
  }
  return (10 - (sum % 10)) % 10
}

function modulo11(digits, coefficients) {
  const sum = coefficients.reduce((acc, c, i) => acc + Number(digits[i]) * c, 0)
  const r = sum % 11
  return r === 0 ? 0 : 11 - r
}

/** Deduce el tipo por el formato: 10 dígitos = cédula, 13 = RUC, otro = pasaporte. */
export function detectType(number) {
  const v = (number ?? '').trim()
  if (onlyDigits(v) && v.length === 10) return IdentificationType.Cedula
  if (onlyDigits(v) && v.length === 13) return IdentificationType.Ruc
  return IdentificationType.Pasaporte
}

/** Devuelve el mensaje de error, o null si el número es válido para el tipo. */
export function validateIdentification(type, number) {
  const v = (number ?? '').trim().toUpperCase()
  if (!v) return 'Ingrese el número de identificación.'

  if (type === IdentificationType.Cedula) {
    if (v.length !== 10 || !onlyDigits(v)) return 'La cédula debe tener exactamente 10 dígitos.'
    if (!validProvince(v)) return 'Los dos primeros dígitos de la cédula no corresponden a una provincia del Ecuador.'
    if (Number(v[2]) >= 6) return 'El tercer dígito de una cédula debe ser menor que 6.'
    return cedulaCheckDigit(v) === Number(v[9]) ? null : 'La cédula no es válida (el dígito verificador no coincide).'
  }

  if (type === IdentificationType.Ruc) {
    if (v.length !== 13 || !onlyDigits(v)) return 'El RUC debe tener exactamente 13 dígitos.'
    if (v === FINAL_CONSUMER) return null
    if (!validProvince(v)) return 'Los dos primeros dígitos del RUC no corresponden a una provincia del Ecuador.'
    const third = Number(v[2])
    let ok = false
    if (third < 6) ok = cedulaCheckDigit(v) === Number(v[9]) && v.slice(10) !== '000'
    else if (third === 6) ok = modulo11(v, [3, 2, 7, 6, 5, 4, 3, 2]) === Number(v[8]) && v.slice(9) !== '0000'
    else if (third === 9) ok = modulo11(v, [4, 3, 2, 7, 6, 5, 4, 3, 2]) === Number(v[9]) && v.slice(10) !== '000'
    return ok ? null : 'El RUC no es válido (el dígito verificador o el establecimiento no coinciden).'
  }

  return /^[A-Z0-9]{5,20}$/.test(v) ? null : 'El pasaporte debe tener entre 5 y 20 letras o números.'
}
