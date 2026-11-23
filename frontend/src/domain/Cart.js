import { roundMoney } from './money'
import { sellableStock, withStock } from './stock'

export class CartRuleError extends Error {
  constructor(message) {
    super(message)
    this.name = 'CartRuleError'
  }
}

/**
 * Carrito de venta (entidad pura, sin React ni HTTP).
 * Calcula un total PROVISIONAL con los precios e impuestos que informó la API;
 * el total definitivo lo confirma Odoo al registrar la venta (RN-03, RN-07).
 * Es inmutable: cada operación devuelve un carrito nuevo, lo que encaja con el estado de React.
 */
export class Cart {
  /** @param {ReadonlyArray<{product: object, quantity: number}>} lines */
  constructor(lines = []) {
    this.lines = Object.freeze(lines.map((l) => Object.freeze({ ...l })))
    Object.freeze(this)
  }

  static empty() {
    return new Cart()
  }

  get isEmpty() {
    return this.lines.length === 0
  }

  get itemCount() {
    return this.lines.reduce((sum, l) => sum + l.quantity, 0)
  }

  /** RF-03: agrega un producto; si ya existe, suma la cantidad. */
  add(product, quantity = 1) {
    assertQuantity(quantity)
    const stock = sellableStock(product)
    const inCart = this.lines.find((l) => l.product.id === product.id)?.quantity ?? 0
    if (stock !== null && inCart + quantity > stock)
      throw new CartRuleError(stock <= 0
        ? `"${product.name}" está agotado.`
        : `No hay más stock de "${product.name}": solo hay ${stock} unidad${stock === 1 ? '' : 'es'} disponible${stock === 1 ? '' : 's'}.`)
    const exists = this.lines.some((l) => l.product.id === product.id)
    const lines = exists
      ? this.lines.map((l) => (l.product.id === product.id ? { ...l, quantity: l.quantity + quantity } : l))
      : [...this.lines, { product, quantity }]
    return new Cart(lines)
  }

  /** RF-04: cambia la cantidad de un producto (RN-02: mayor que cero). */
  setQuantity(productId, quantity) {
    assertQuantity(quantity)
    return new Cart(this.lines.map((l) => (l.product.id === productId ? { ...l, quantity } : l)))
  }

  /**
   * Actualiza el stock de los productos del carrito con lo que informó Odoo, SIN tocar las cantidades.
   * Devuelve este mismo carrito si no hubo cambios (para no repintar la pantalla).
   */
  withStock(stockById) {
    const lines = this.lines.map((l) => {
      const product = withStock(l.product, stockById.get(l.product.id))
      return product === l.product ? l : { ...l, product }
    })
    return lines.every((l, i) => l === this.lines[i]) ? this : new Cart(lines)
  }

  /** RF-04: quita un producto del carrito. */
  remove(productId) {
    return new Cart(this.lines.filter((l) => l.product.id !== productId))
  }

  /** Importes por línea, redondeados por línea como en Odoo. */
  lineAmounts(line) {
    const subtotal = roundMoney(line.product.unitPrice * line.quantity)
    const tax = roundMoney((subtotal * line.product.taxRatePercent) / 100)
    return { subtotal, tax, total: roundMoney(subtotal + tax) }
  }

  /** RF-05: totales provisionales (sin descuento). */
  get totals() {
    let subtotal = 0
    let tax = 0
    for (const line of this.lines) {
      const amounts = this.lineAmounts(line)
      subtotal += amounts.subtotal
      tax += amounts.tax
    }
    subtotal = roundMoney(subtotal)
    tax = roundMoney(tax)
    return { subtotal, tax, total: roundMoney(subtotal + tax) }
  }

  /** Datos que se envían a la API: ids, cantidades y el precio que vio el operador. */
  toSaleLines() {
    return this.lines.map((l) => ({ productId: l.product.id, quantity: l.quantity, unitPrice: l.product.unitPrice }))
  }

  /** Huella del contenido: si cambia, la venta es otra operación (otra clave de idempotencia). */
  fingerprint() {
    return this.lines
      .map((l) => `${l.product.id}x${l.quantity}`)
      .sort()
      .join('|')
  }
}

function assertQuantity(quantity) {
  if (!Number.isFinite(quantity) || quantity <= 0) {
    throw new CartRuleError('La cantidad debe ser mayor que cero.')
  }
  if (quantity > 10000) {
    throw new CartRuleError('La cantidad máxima por línea es 10 000.')
  }
}
