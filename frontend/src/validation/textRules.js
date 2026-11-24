/**
 * Reglas de texto compartidas con la API (backend: PosOdoo.Application/Validation/TextRules.cs).
 * Si se cambia una regla aquí, hay que cambiarla también allá.
 */
export const Limits = Object.freeze({
  emailMax: 50,
  emailLocalPartMax: 30,
  passwordMax: 50,
  passwordMin: 8,
  productNameMax: 60,
  productCodeMax: 10,
  barcodeMax: 20,
  priceMax: 100000,
  stockMax: 100000,
  nameMin: 3,
  nameMax: 100,
  searchMax: 60,
  orderNumberMax: 30,
  identificationMax: 20,
  quantityMax: 10000,
  quantityDigits: 5,
  cashMax: 100000,
})

const EMAIL = /^[A-Za-z0-9]+([._-][A-Za-z0-9]+)*@[A-Za-z0-9]+([.-][A-Za-z0-9]+)*\.[A-Za-z]{2,}$/

/** true cuando un mismo carácter aparece 'length' o más veces seguidas ("aaaa"): típico de texto sin sentido. */
export function hasRepeatedRun(value, length) {
  const v = String(value ?? '').toLowerCase()
  let run = 1
  for (let i = 1; i < v.length; i++) {
    run = v[i] === v[i - 1] ? run + 1 : 1
    if (run >= length) return true
  }
  return false
}

/** Correo estricto: letras, dígitos y . _ - ; sin espacios ni símbolos; sin "llll" repetido. */
export function isEmail(value) {
  const v = String(value ?? '')
  if (!v || v.length > Limits.emailMax || !EMAIL.test(v)) return false
  return v.indexOf('@') <= Limits.emailLocalPartMax && !hasRepeatedRun(v, 4)
}

/** Nombre o razón social: letras, números, espacios y . , & ' - ; al menos 3 letras. */
export function isPersonOrCompanyName(value) {
  const v = String(value ?? '')
  return /^[\p{L}0-9 .,&'-]+$/u.test(v) && (v.match(/\p{L}/gu) ?? []).length >= 3
}

/** Monto con punto decimal y como máximo 2 decimales (ej. 20, 20.5, 20.50). */
export function isMoney(value) {
  return /^\d{1,6}(\.\d{1,2})?$/.test(String(value ?? ''))
}
