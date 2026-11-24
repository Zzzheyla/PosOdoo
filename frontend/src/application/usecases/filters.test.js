import { describe, expect, it, vi } from 'vitest'
import { createSalesHistory, periodStart } from './salesHistory'
import { createListCategories, createSearchProducts } from './searchProducts'

describe('Filtros segmentados del historial (sin React ni HTTP)', () => {
  const now = new Date(2026, 10, 23, 15, 30) // 23 nov 2026, 15:30 hora local

  it('calcula el inicio de cada periodo desde la medianoche local', () => {
    expect(periodStart('today', now)).toBe(new Date(2026, 10, 23).toISOString())
    expect(periodStart('7d', now)).toBe(new Date(2026, 10, 17).toISOString())
    expect(periodStart('30d', now)).toBe(new Date(2026, 9, 25).toISOString())
    expect(periodStart('all', now)).toBeNull()
  })

  it('envía cada filtro segmentado por separado, recortado y solo si es válido', async () => {
    const salesGateway = { search: vi.fn(async () => ({ items: [], totalCount: 0 })) }
    const history = createSalesHistory({ salesGateway, usersGateway: {}, now: () => now })

    await history.list({ page: 2, pageSize: 10, cashierId: 7, registerId: 3, state: 'cancel', period: 'today',
      number: '  000123 ', customer: ' María ', identification: '1710034065' })
    expect(salesGateway.search).toHaveBeenCalledWith({
      page: 2, pageSize: 10, cashierId: 7, registerId: 3, state: 'cancel', from: new Date(2026, 10, 23).toISOString(),
      number: '000123', customer: 'María', identification: '1710034065',
    })

    await history.list({ state: 'inventado', period: 'all', number: '   ' })
    expect(salesGateway.search).toHaveBeenLastCalledWith({
      page: 1, pageSize: 10, cashierId: null, registerId: null, state: null, from: null, number: null, customer: null, identification: null,
    })
  })

  it('nunca envía un filtro más largo que el máximo de la API', async () => {
    const salesGateway = { search: vi.fn(async () => ({ items: [], totalCount: 0 })) }
    await createSalesHistory({ salesGateway, usersGateway: {} }).list({ customer: 'x'.repeat(80), number: '1'.repeat(40) })
    const sent = salesGateway.search.mock.calls[0][0]
    expect(sent.customer).toHaveLength(60)
    expect(sent.number).toHaveLength(30)
  })
})

describe('Catálogo: búsqueda mientras se escribe y filtro por categoría', () => {
  it('envía el texto recortado y la categoría seleccionada', async () => {
    const productsGateway = { search: vi.fn(async () => []) }
    await createSearchProducts({ productsGateway })({ name: '  cuad ', code: ' PROD-00 ', barcode: '779' }, 2)
    expect(productsGateway.search).toHaveBeenCalledWith({ name: 'cuad', code: 'PROD-00', barcode: '779' }, 2)
  })

  it('sin texto ni categoría pide el catálogo completo', async () => {
    const productsGateway = { search: vi.fn(async () => []) }
    await createSearchProducts({ productsGateway })({ name: '   ', code: '', barcode: undefined })
    expect(productsGateway.search).toHaveBeenCalledWith({ name: undefined, code: undefined, barcode: undefined }, undefined)
  })

  it('las categorías vienen de Odoo a través de la API', async () => {
    const productsGateway = { categories: vi.fn(async () => [{ id: 1, name: 'Cuadernos' }]) }
    expect(await createListCategories({ productsGateway })()).toEqual([{ id: 1, name: 'Cuadernos' }])
  })
})

describe('Cajas: nombre de la caja', () => {
  it('acepta letras, números y espacios entre 3 y 30 caracteres', async () => {
    const { cajaNameError } = await import('./administration')
    expect(cajaNameError('Caja 4')).toBeNull()
    for (const bad of ['', 'ab', 'Caja <4>', 'x'.repeat(31), 'Cajaaaaa']) expect(cajaNameError(bad)).not.toBeNull()
  })
})
