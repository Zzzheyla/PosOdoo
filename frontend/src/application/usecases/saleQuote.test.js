import { describe, expect, it, vi } from 'vitest'
import { Cart } from '../../domain/Cart'
import { createSaleQuote } from './saleQuote'

describe('cotización', () => {
  it('envía las líneas del carrito y el código de descuento', async () => {
    const salesGateway = { quote: vi.fn(async () => ({ total: 51.75 })) }
    const product = { id: 3, name: 'Cuaderno', unitPrice: 10, taxRatePercent: 15, taxIds: [1], tracksStock: false }
    const result = await createSaleQuote({ salesGateway }).quote({ cart: Cart.empty().add(product, 5), discountCode: 'TOTAL10' })
    expect(result.total).toBe(51.75)
    expect(salesGateway.quote).toHaveBeenCalledWith({
      lines: [{ productId: 3, quantity: 5, unitPrice: 10 }], discountCode: 'TOTAL10',
    })
  })
})
