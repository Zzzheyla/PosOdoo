import { describe, expect, it } from 'vitest'
import { productValidator } from './validators/productValidator'

const valid = { name: 'Lapiz azul', code: 'LAP-01', barcode: '7861000000028', price: '1.25', initialStock: '20' }
const errorsOf = (patch) => productValidator.validate({ ...valid, ...patch }).errors.map((e) => e.property)

describe('alta de producto', () => {
  it('acepta datos correctos y opcionales vacíos', () => {
    expect(productValidator.validate(valid).isValid).toBe(true)
    expect(productValidator.validate({ ...valid, barcode: '', initialStock: '' }).isValid).toBe(true)
  })
  it('el nombre solo admite letras y espacios', () => {
    expect(errorsOf({ name: 'Lapiz 2' })).toContain('name')
    expect(errorsOf({ name: '' })).toContain('name')
    expect(errorsOf({ name: 'ab' })).toContain('name')
  })
  it('valida código y código de barras', () => {
    expect(errorsOf({ code: '' })).toContain('code')
    expect(errorsOf({ code: 'LAP 01' })).toContain('code')
    expect(errorsOf({ barcode: '78A' })).toContain('barcode')
  })
  it('el precio debe ser positivo, con hasta 2 decimales y no pasar el máximo', () => {
    for (const price of ['', '0', '1.255', '-1', '100001']) expect(errorsOf({ price })).toContain('price')
  })
  it('el stock inicial es entero y no pasa el máximo', () => {
    expect(errorsOf({ initialStock: '1.5' })).toContain('initialStock')
    expect(errorsOf({ initialStock: '100001' })).toContain('initialStock')
  })
})
