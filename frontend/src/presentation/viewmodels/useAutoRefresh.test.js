import { describe, expect, it } from 'vitest'
import { sameData } from './useAutoRefresh'

describe('sameData', () => {
  it('detecta listas iguales aunque sean objetos distintos', () => {
    expect(sameData([{ id: 1, state: 'paid' }], [{ id: 1, state: 'paid' }])).toBe(true)
  })
  it('detecta cambios de estado', () => {
    expect(sameData([{ id: 1, state: 'paid' }], [{ id: 1, state: 'invoiced' }])).toBe(false)
  })
})
