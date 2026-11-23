import { describe, expect, it } from 'vitest'
import { applyFilter } from './inputFilters'

describe('Filtros de entrada de los buscadores', () => {
  it('N.º de orden e identificación del historial: solo números', () => {
    expect(applyFilter('digits', 'CM/00-12a3', 30)).toBe('001 23'.replace(' ', ''))
    expect(applyFilter('digits', '17 10-034.065x', 20)).toBe('1710034065')
  })

  it('Cliente del historial: solo letras y espacios (con tildes y ñ), sin números ni especiales', () => {
    expect(applyFilter('letters', 'María Núñez 123 @#-', 60)).toBe('María Núñez  ')
    expect(applyFilter('letters', 'Ana-López_9', 60)).toBe('AnaLópez')
  })

  it('Catálogo: el código admite letras, números y / _ -, y el código de barras solo números', () => {
    expect(applyFilter('code', 'PROD 001*#', 30)).toBe('PROD001')
    expect(applyFilter('code', 'CM-001/a_b', 30)).toBe('CM-001/a_b')
    expect(applyFilter('digits', '7790-999abc', 20)).toBe('7790999')
  })

  it('recorta al máximo de caracteres del campo', () => {
    expect(applyFilter('digits', '123456789012345678901234', 20)).toHaveLength(20)
  })
})
