import { describe, expect, it, vi } from 'vitest'
import { Cart } from '../../domain/Cart'
import { createPendingSales } from './pendingSales'

const product = { id: 3, name: 'Cuaderno', unitPrice: 10, taxRatePercent: 15, taxIds: [1], tracksStock: false }
const cartWith = () => Cart.empty().add(product, 2)
const gateway = (over = {}) => ({
  savePending: vi.fn(async () => ({ orderId: 5, orderName: 'Pendiente 1', state: 'draft', total: 23 })),
  payPending: vi.fn(async () => ({ orderId: 5, state: 'paid', change: 7 })),
  cancelPending: vi.fn(async () => undefined),
  ...over,
})

describe('ventas pendientes', () => {
  it('guarda las líneas y el descuento sin enviar ningún pago', async () => {
    const g = gateway()
    await createPendingSales({ salesGateway: g }).save({ cart: cartWith(), discountCode: 'NINGUNO' })
    const body = g.savePending.mock.calls[0][0]
    expect(body.lines).toHaveLength(1)
    expect(body.discountCode).toBe('NINGUNO')
    expect(body).not.toHaveProperty('paymentMethodId')
  })

  it('no guarda un carrito vacío ni un cliente con identificación inválida', async () => {
    const g = gateway()
    const svc = createPendingSales({ salesGateway: g })
    await expect(svc.save({ cart: Cart.empty() })).rejects.toThrow(/al menos un producto/)
    await expect(svc.save({ cart: cartWith(), customer: { identificationType: 'cedula', identification: '123' } })).rejects.toBeTruthy()
    expect(g.savePending).not.toHaveBeenCalled()
  })

  it('cobra en efectivo y rechaza efectivo insuficiente antes de llamar a la API', async () => {
    const g = gateway()
    const svc = createPendingSales({ salesGateway: g })
    await expect(svc.pay(5, { paymentMethodId: 1, cashReceived: '10', total: 23 })).rejects.toThrow(/no alcanza/)
    expect(g.payPending).not.toHaveBeenCalled()
    const result = await svc.pay(5, { paymentMethodId: 1, cashReceived: '30', total: 23 })
    expect(result.state).toBe('paid')
    expect(g.payPending).toHaveBeenCalledWith(5, { paymentMethodId: 1, cashReceived: 30 })
  })

  it('exige método de pago y solo informa éxito si Odoo confirma el cobro', async () => {
    const svc = createPendingSales({ salesGateway: gateway({ payPending: vi.fn(async () => ({ state: 'draft' })) }) })
    await expect(svc.pay(5, { total: 23 })).rejects.toThrow(/método de pago/)
    await expect(svc.pay(5, { paymentMethodId: 2, paymentType: 'bank', total: 23 })).rejects.toThrow(/no confirmó/)
  })

  it('cancela por id', async () => {
    const g = gateway()
    await createPendingSales({ salesGateway: g }).cancel(5)
    expect(g.cancelPending).toHaveBeenCalledWith(5)
  })
})
