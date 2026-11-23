import { describe, expect, it } from 'vitest'
import { IdentificationType as T, detectType, validateIdentification } from './identification'

describe('Identificación ecuatoriana (mismas reglas que el backend)', () => {
  it.each(['1710034065', '0926687856', '1804567897'])('acepta la cédula válida %s', (c) => {
    expect(validateIdentification(T.Cedula, c)).toBeNull()
  })

  it.each([
    ['1710034064', 'dígito verificador'],
    ['171003406', '10 dígitos'],
    ['2610034065', 'provincia'],
    ['1770034065', 'tercer dígito'],
  ])('rechaza la cédula %s (%s)', (c, motivo) => {
    expect(validateIdentification(T.Cedula, c)).toContain(motivo)
  })

  it.each(['1710034065001', '1790011674001', '0990004196001', '1760001550001', '9999999999999'])('acepta el RUC %s', (r) => {
    expect(validateIdentification(T.Ruc, r)).toBeNull()
  })

  it.each(['1710034065000', '1790011675001', '1760001560001'])('rechaza el RUC %s', (r) => {
    expect(validateIdentification(T.Ruc, r)).not.toBeNull()
  })

  it('valida pasaportes alfanuméricos de 5 a 20 caracteres', () => {
    expect(validateIdentification(T.Pasaporte, 'A1234567')).toBeNull()
    expect(validateIdentification(T.Pasaporte, '1234')).not.toBeNull()
    expect(validateIdentification(T.Pasaporte, 'AB-12345')).not.toBeNull()
  })

  it('deduce el tipo por el formato', () => {
    expect(detectType('1710034065')).toBe(T.Cedula)
    expect(detectType('1710034065001')).toBe(T.Ruc)
    expect(detectType('A1234567')).toBe(T.Pasaporte)
  })
})
