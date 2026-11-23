import { describe, expect, it, vi } from 'vitest'
import { createRefreshStock } from './searchProducts'

describe('Consulta de stock en vivo', () => {
  it('pide cada producto una sola vez y no consulta si no hay productos', async () => {
    const productsGateway = { stock: vi.fn(async () => [{ id: 3, tracksStock: true, quantityAvailable: 7 }]) }
    const refreshStock = createRefreshStock({ productsGateway })

    expect(await refreshStock([3, 3, 4])).toEqual([{ id: 3, tracksStock: true, quantityAvailable: 7 }])
    expect(productsGateway.stock).toHaveBeenCalledWith([3, 4])

    expect(await refreshStock([])).toEqual([])
    expect(productsGateway.stock).toHaveBeenCalledTimes(1)
  })

  it('manda como máximo 100 productos', async () => {
    const productsGateway = { stock: vi.fn(async () => []) }
    await createRefreshStock({ productsGateway })(Array.from({ length: 150 }, (_, i) => i + 1))
    expect(productsGateway.stock.mock.calls[0][0]).toHaveLength(100)
  })
})
