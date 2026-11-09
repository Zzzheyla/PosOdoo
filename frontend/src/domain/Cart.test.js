import { describe, expect, it } from 'vitest'
import { Cart, CartRuleError } from './Cart'

const cuaderno = { id: 3, name: 'Cuaderno universitario', unitPrice: 10, taxRatePercent: 15 }
const boligrafo = { id: 4, name: 'Bolígrafo azul', unitPrice: 15, taxRatePercent: 15 }

describe('P07 · Carrito: cantidades y total provisional', () => {
  it('agrega productos y calcula el total como Odoo (25 + 3.75 = 28.75)', () => {
    const cart = Cart.empty().add(cuaderno).add(boligrafo)
    expect(cart.totals).toEqual({ subtotal: 25, tax: 3.75, total: 28.75 })
  })

  it('agregar el mismo producto suma la cantidad en una sola línea', () => {
    const cart = Cart.empty().add(cuaderno).add(cuaderno, 2)
    expect(cart.lines).toHaveLength(1)
    expect(cart.lines[0].quantity).toBe(3)
    expect(cart.totals.total).toBe(34.5)
  })

  it('cambiar la cantidad actualiza el total provisional', () => {
    const cart = Cart.empty().add(cuaderno).add(boligrafo).setQuantity(4, 3)
    expect(cart.totals).toEqual({ subtotal: 55, tax: 8.25, total: 63.25 })
  })

  it('quitar un producto lo elimina y recalcula', () => {
    const cart = Cart.empty().add(cuaderno).add(boligrafo).remove(3)
    expect(cart.lines.map((l) => l.product.id)).toEqual([4])
    expect(cart.totals.total).toBe(17.25)
  })

  it('rechaza cantidad cero o negativa (RN-02) sin cambiar el carrito', () => {
    const cart = Cart.empty().add(cuaderno)
    expect(() => cart.setQuantity(3, 0)).toThrow(CartRuleError)
    expect(() => cart.setQuantity(3, -1)).toThrow(CartRuleError)
    expect(() => cart.setQuantity(3, Number.NaN)).toThrow(CartRuleError)
    expect(cart.lines[0].quantity).toBe(1)
  })

  it('es inmutable: cada operación devuelve un carrito nuevo', () => {
    const empty = Cart.empty()
    const withOne = empty.add(cuaderno)
    expect(empty.isEmpty).toBe(true)
    expect(withOne.isEmpty).toBe(false)
  })

  it('envía a la API solo ids, cantidades y el precio mostrado', () => {
    const cart = Cart.empty().add(cuaderno, 2)
    expect(cart.toSaleLines()).toEqual([{ productId: 3, quantity: 2, unitPrice: 10 }])
  })
})
