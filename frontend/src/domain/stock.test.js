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
