import { describe, expect, it, vi } from 'vitest'
import { Cart } from '../../domain/Cart'
import { ErrorKind, OperationError } from '../OperationError'
import { createCheckout } from './checkoutSale'

const cuaderno = { id: 3, name: 'Cuaderno', unitPrice: 10, taxRatePercent: 15 }
const boligrafo = { id: 4, name: 'Bolígrafo', unitPrice: 15, taxRatePercent: 15 }
const paid = { orderId: 2, orderName: 'My Company - 000002', state: 'paid', total: 28.75 }

function setup(register) {
  let n = 0
  const salesGateway = { register: vi.fn(register) }
  const checkout = createCheckout({ salesGateway, newKey: () => `key-${++n}` })
  return { salesGateway, checkout }
}

const cart = Cart.empty().add(cuaderno).add(boligrafo)

describe('Caso de uso Cobrar venta (sin React ni HTTP)', () => {
  it('no envía una venta sin productos (RN-01)', async () => {
    const { salesGateway, checkout } = setup(async () => paid)
    await expect(checkout.confirm({ cart: Cart.empty(), paymentMethodId: 1 })).rejects.toMatchObject({ kind: ErrorKind.Validation })
    expect(salesGateway.register).not.toHaveBeenCalled()
  })

  it('envía las líneas, el pago y una clave de idempotencia', async () => {
    const { salesGateway, checkout } = setup(async () => paid)
    const result = await checkout.confirm({ cart, paymentMethodId: 1, discountCode: 'NINGUNO' })
    expect(result).toBe(paid)
    expect(salesGateway.register).toHaveBeenCalledWith(
      { lines: cart.toSaleLines(), paymentMethodId: 1, discountCode: 'NINGUNO' },
      'key-1',
    )
  })

  it('tras un resultado incierto, el reintento usa la MISMA clave (no duplica)', async () => {
    const uncertain = new OperationError({ kind: ErrorKind.Uncertain, message: 'sin confirmar', retryable: true })
    const { salesGateway, checkout } = setup(vi.fn().mockRejectedValueOnce(uncertain).mockResolvedValueOnce(paid))

    await expect(checkout.confirm({ cart, paymentMethodId: 1 })).rejects.toBe(uncertain)
    await checkout.confirm({ cart, paymentMethodId: 1 })

    const keys = salesGateway.register.mock.calls.map((c) => c[1])
    expect(keys).toEqual(['key-1', 'key-1'])
  })

  it('si el carrito cambia, es otra venta y usa otra clave', async () => {
    const { salesGateway, checkout } = setup(vi.fn().mockRejectedValueOnce(new OperationError({ kind: ErrorKind.Uncertain, message: 'x' })).mockResolvedValue(paid))

    await expect(checkout.confirm({ cart, paymentMethodId: 1 })).rejects.toBeDefined()
    await checkout.confirm({ cart: cart.setQuantity(3, 2), paymentMethodId: 1 })

    const keys = salesGateway.register.mock.calls.map((c) => c[1])
    expect(keys).toEqual(['key-1', 'key-2'])
  })

  it('no declara éxito si Odoo no confirmó la venta como pagada (RN-07)', async () => {
    const { checkout } = setup(async () => ({ ...paid, state: 'draft' }))
    await expect(checkout.confirm({ cart, paymentMethodId: 1 })).rejects.toMatchObject({ kind: ErrorKind.Rejected })
  })

  it('envía el efectivo recibido y el cliente identificado', async () => {
    const { salesGateway, checkout } = setup(async () => paid)
    const customer = { identificationType: 'cedula', identification: '1710034065', name: 'Cliente' }

    await checkout.confirm({ cart, paymentMethodId: 1, paymentType: 'cash', cashReceived: '50', customer })

    expect(salesGateway.register.mock.calls[0][0]).toMatchObject({ cashReceived: 50, customer })
  })

  it('sin cliente no envía customer (Consumidor Final)', async () => {
    const { salesGateway, checkout } = setup(async () => paid)
    await checkout.confirm({ cart, paymentMethodId: 1 })
    expect(salesGateway.register.mock.calls[0][0].customer).toBeUndefined()
  })

  it('no envía la venta si el efectivo no alcanza', async () => {
    const { salesGateway, checkout } = setup(async () => paid)
    await expect(checkout.confirm({ cart, paymentMethodId: 1, paymentType: 'cash', cashReceived: 20 }))
      .rejects.toMatchObject({ kind: ErrorKind.Validation })
    expect(salesGateway.register).not.toHaveBeenCalled()
  })

  it('no envía la venta con una cédula inválida', async () => {
    const { salesGateway, checkout } = setup(async () => paid)
    const customer = { identificationType: 'cedula', identification: '1710034064', name: 'X' }
    await expect(checkout.confirm({ cart, paymentMethodId: 1, customer })).rejects.toMatchObject({ kind: ErrorKind.Validation })
    expect(salesGateway.register).not.toHaveBeenCalled()
  })

  it('si cambia el cliente, es otra venta y usa otra clave', async () => {
    const uncertain = new OperationError({ kind: ErrorKind.Uncertain, message: 'x' })
    const { salesGateway, checkout } = setup(vi.fn().mockRejectedValueOnce(uncertain).mockResolvedValue(paid))
    await expect(checkout.confirm({ cart, paymentMethodId: 1 })).rejects.toBe(uncertain)
    await checkout.confirm({ cart, paymentMethodId: 1, customer: { identificationType: 'cedula', identification: '1710034065' } })
    expect(salesGateway.register.mock.calls.map((c) => c[1])).toEqual(['key-1', 'key-2'])
  })
})

