import { describe, expect, it } from 'vitest'
import { Cart, CartRuleError } from './Cart'
import { sellableStock } from './stock'
import { saleValidator } from '../validation/validators/saleValidator'

const producto = (extra = {}) => ({ id: 3, name: 'Cuaderno', unitPrice: 10, taxRatePercent: 15, tracksStock: true, quantityAvailable: 3, ...extra })

describe('Stock de Odoo en el carrito', () => {
  it('sin control de inventario no hay límite; con control, es la cantidad disponible (nunca negativa)', () => {
    expect(sellableStock(producto({ tracksStock: false }))).toBeNull()
    expect(sellableStock(producto())).toBe(3)
    expect(sellableStock(producto({ quantityAvailable: -4 }))).toBe(0)
  })

  it('no deja agregar más unidades de las que hay y avisa en español', () => {
    let cart = Cart.empty().add(producto(), 3)
    expect(() => cart.add(producto(), 1)).toThrow(CartRuleError)
    expect(() => cart.add(producto(), 1)).toThrow(/solo hay 3 unidades/)
    expect(() => Cart.empty().add(producto({ quantityAvailable: 0 }), 1)).toThrow(/agotado/)
    expect(cart.itemCount).toBe(3)
  })

  it('un producto sin control de inventario se puede agregar sin tope de stock', () => {
    const cart = Cart.empty().add(producto({ tracksStock: false }), 500)
    expect(cart.itemCount).toBe(500)
  })
})

const modelo = (quantity, stock) => ({
  sessionOpen: true, paymentMethodId: 1, paymentType: 'card', cashReceived: '', total: 10, hasDiscount: false,
  lines: [{ productId: 3, name: 'Cuaderno', quantity, unitPrice: 10, stock }],
  customer: { mode: 'final' },
})

describe('Validación de stock antes de cobrar', () => {
  it('la cantidad mayor al stock bloquea la venta con mensaje', () => {
    const { errors, isValid } = saleValidator.validate(modelo('6', 5))
    expect(isValid).toBe(false)
    expect(JSON.stringify(errors)).toMatch(/lines\[0\]\.quantity/)
    expect(JSON.stringify(errors)).toMatch(/solo hay 5 unidades/)
  })

  it('stock agotado bloquea la venta', () => {
    const { errors, isValid } = saleValidator.validate(modelo('1', 0))
    expect(isValid).toBe(false)
    expect(JSON.stringify(errors)).toMatch(/agotado/)
  })

  it('hasta el último disponible y los productos sin inventario pasan', () => {
    expect(saleValidator.validate(modelo('5', 5)).isValid).toBe(true)
    expect(saleValidator.validate(modelo('500', null)).isValid).toBe(true)
  })
})

describe('Stock en vivo: se actualiza sin tocar el carrito ni repintar', () => {
  const info = (extra) => new Map([[3, { id: 3, tracksStock: true, quantityAvailable: 0, ...extra }]])

  it('el producto cambia solo si el stock cambió (si no, devuelve el mismo objeto)', async () => {
    const { withStock } = await import('./stock')
    const p = producto({ quantityAvailable: 10 })
    expect(withStock(p, { id: 3, tracksStock: true, quantityAvailable: 10 })).toBe(p)
    expect(withStock(p, undefined)).toBe(p)
    expect(withStock(p, { id: 3, tracksStock: true, quantityAvailable: 0 })).toMatchObject({ quantityAvailable: 0, tracksStock: true })
  })

  it('el carrito conserva la cantidad aunque el stock baje a 0, y la validación avisa', () => {
    const cart = Cart.empty().add(producto({ quantityAvailable: 10 }), 4)
    const next = cart.withStock(info({ quantityAvailable: 0 }))
    expect(next.lines[0].quantity).toBe(4)
    expect(sellableStock(next.lines[0].product)).toBe(0)
    const { isValid, errors } = saleValidator.validate({
      sessionOpen: true, paymentMethodId: 1, paymentType: 'card', cashReceived: '', total: 46, hasDiscount: false,
      lines: [{ productId: 3, name: 'Cuaderno', quantity: '4', unitPrice: 10, stock: sellableStock(next.lines[0].product) }],
      customer: { mode: 'final' },
    })
    expect(isValid).toBe(false)
    expect(JSON.stringify(errors)).toMatch(/agotado/)
  })

  it('si nada cambió, devuelve el mismo carrito (no hay repintado)', () => {
    const cart = Cart.empty().add(producto({ quantityAvailable: 10 }), 2)
    expect(cart.withStock(info({ quantityAvailable: 10 }))).toBe(cart)
    expect(cart.withStock(new Map())).toBe(cart)
  })
})
