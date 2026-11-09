// Redondeo monetario igual al del backend y Odoo: 2 decimales, mitad hacia arriba.
export function roundMoney(value) {
  return Math.round((value + Number.EPSILON) * 100) / 100
}

export function formatMoney(value) {
  return new Intl.NumberFormat('es-EC', { style: 'currency', currency: 'USD' }).format(value ?? 0)
}
