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

  it('Catálogo: código y código de barras admiten letras, números y / _ -; el código se corta a 10 caracteres', () => {
    expect(applyFilter('code', 'PROD 001*#', 10)).toBe('PROD001')
    expect(applyFilter('code', 'CM-001/a_b', 20)).toBe('CM-001/a_b')
    expect(applyFilter('code', 'CM-00000250000', 10)).toBe('CM-0000025')
    expect(applyFilter('digits', '779-AB 0000001*', 20)).toBe('7790000001')
  })

  it('Catálogo: el nombre admite solo letras y espacios (con tildes), sin números ni símbolos', () => {
    expect(applyFilter('letters', "Bolígrafo Norma #25 ($'./-)", 60)).toBe('Bolígrafo Norma  ')
  })

  it('Historial: la identificación admite letras y números (cédula, RUC, pasaporte, PCM0000001)', () => {
    expect(applyFilter('alphanumeric', 'pcm-0000001 *', 20)).toBe('PCM0000001')
  })

  it('recorta al máximo de caracteres del campo', () => {
    expect(applyFilter('digits', '123456789012345678901234', 20)).toHaveLength(20)
  })
})
