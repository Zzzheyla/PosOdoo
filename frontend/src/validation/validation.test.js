import { describe, expect, it } from 'vitest'
import { applyFilter, identificationFilter } from '../presentation/inputFilters'
import { ModelValidator, ValidationConstraint, createValidatorHub } from './ModelValidator'
import { hasRepeatedRun, isEmail } from './textRules'
import { loginValidator } from './validators/loginValidator'
import { saleValidator } from './validators/saleValidator'

const messages = (result, property) => result.errors.filter((e) => e.property === property).map((e) => e.message)

const sale = (overrides = {}) => ({
  sessionOpen: true,
  lines: [{ productId: 1, name: 'Cuaderno', quantity: '2', unitPrice: 10 }],
  paymentMethodId: 1,
  paymentType: 'cash',
  cashReceived: '',
  total: 23,
  hasDiscount: false,
  customer: { mode: 'final', type: 'cedula', number: '', name: '', email: '', lookupStatus: 'idle' },
  ...overrides,
})

describe('Motor de validación (como AbstractModelValidator de NorthWind)', () => {
  it('encadena reglas y se detiene en la primera falla si se pide', () => {
    const v = new ModelValidator()
    v.ruleFor('name').stopOnFirstFailure().notEmpty('Requerido').minLength(3, 'Muy corto')
    expect(messages(v.validate({ name: '' }), 'name')).toEqual(['Requerido'])
    expect(messages(v.validate({ name: 'Al' }), 'name')).toEqual(['Muy corto'])
    expect(v.validate({ name: 'Ana' }).isValid).toBe(true)
  })

  it('valida cada elemento de una colección con su ruta', () => {
    const result = saleValidator.validate(sale({ lines: [{ quantity: '1', unitPrice: 1 }, { quantity: '0', unitPrice: 1 }] }))
    expect(messages(result, 'lines[1].quantity')).toEqual(['La cantidad debe ser mayor que cero.'])
  })

  it('el hub solo aplica los validadores condicionales si no hubo errores antes', () => {
    const first = new ModelValidator()
    first.ruleFor('a').notEmpty('Falta a')
    const second = new ModelValidator(ValidationConstraint.ValidateIfThereAreNoPreviousErrors)
    second.ruleFor('b').notEmpty('Falta b')
    const hub = createValidatorHub(second, first)
    expect(hub.validate({}).errors.map((e) => e.message)).toEqual(['Falta a'])
    expect(hub.validate({ a: 'x' }).errors.map((e) => e.message)).toEqual(['Falta b'])
  })
})

describe('Cantidad: no se puede guardar con 0, negativa, decimal o vacía', () => {
  it.each([
    ['', 'Ingrese la cantidad.'],
    ['0', 'La cantidad debe ser mayor que cero.'],
    ['-1', 'La cantidad debe ser mayor que cero.'],
    ['1.5', 'La cantidad debe ser un número entero.'],
    ['10001', 'La cantidad máxima por línea es 10.000.'],
  ])('"%s" → %s', (quantity, message) => {
    const result = saleValidator.validate(sale({ lines: [{ quantity, unitPrice: 10 }] }))
    expect(result.isValid).toBe(false)
    expect(messages(result, 'lines[0].quantity')).toEqual([message])
  })

  it('el precio negativo también se rechaza en español', () => {
    const result = saleValidator.validate(sale({ lines: [{ quantity: '1', unitPrice: -5 }] }))
    expect(messages(result, 'lines[0].unitPrice')).toEqual(['El precio no puede ser negativo.'])
  })

  it('una venta correcta no tiene errores', () => {
    expect(saleValidator.validate(sale()).isValid).toBe(true)
  })
})

describe('Cobro y cliente', () => {
  it('el efectivo debe cubrir el total y tener formato de dinero', () => {
    expect(messages(saleValidator.validate(sale({ cashReceived: '20' })), 'cashReceived')).toEqual(['El efectivo recibido no alcanza para cubrir el total.'])
    expect(messages(saleValidator.validate(sale({ cashReceived: '20.555' })), 'cashReceived')[0]).toMatch(/hasta 2 decimales/)
    expect(saleValidator.validate(sale({ cashReceived: '50' })).isValid).toBe(true)
  })

  it('un cliente nuevo exige nombre válido y correo con formato estricto', () => {
    const customer = { mode: 'identified', type: 'cedula', number: '0926687856', name: 'Jo', email: 'jo lopez@x.com', lookupStatus: 'notfound' }
    const result = saleValidator.validate(sale({ customer }))
    expect(messages(result, 'customer.name')).toEqual(['El nombre debe tener al menos 3 caracteres.'])
    expect(messages(result, 'customer.email')[0]).toMatch(/no tiene un formato válido/)
  })

  it('la cédula se valida con el dígito verificador y el mensaje es el del dominio', () => {
    const customer = { mode: 'identified', type: 'cedula', number: '1710034064', name: '', email: '', lookupStatus: 'idle' }
    expect(messages(saleValidator.validate(sale({ customer })), 'customer.number')[0]).toMatch(/dígito verificador/)
  })

  it('no deja cobrar mientras el cliente se está verificando en Odoo', () => {
    const customer = { mode: 'identified', type: 'cedula', number: '1710034065', name: '', email: '', lookupStatus: 'searching' }
    expect(messages(saleValidator.validate(sale({ customer })), 'customer.lookup')).toEqual(['Espere a que termine la verificación del cliente en Odoo.'])
  })
})

describe('Login', () => {
  it('valida cada campo por separado', () => {
    const result = loginValidator.validate({ login: 'ana@', password: '' })
    expect(messages(result, 'login')).toEqual(['Ingrese un correo válido, por ejemplo ana@empresa.com.'])
    expect(messages(result, 'password')).toEqual(['Ingrese su contraseña.'])
    expect(loginValidator.validate({ login: 'ana@posodoo.local', password: 'ana12345' }).isValid).toBe(true)
  })
})

describe('Reglas de texto (iguales a TextRules.cs)', () => {
  it('correo estricto y sin letras repetidas', () => {
    expect(isEmail('maria.lopez@correo.com')).toBe(true)
    expect(isEmail('maria!@correo.com')).toBe(false)
    expect(isEmail('llllll@correo.com')).toBe(false)
    expect(hasRepeatedRun('Juaaaan', 4)).toBe(true)
  })
})

describe('Filtros de entrada (bloquean caracteres mientras se escribe)', () => {
  it('la cantidad solo acepta dígitos y como máximo 5', () => {
    expect(applyFilter('qty', '-1', 5)).toBe('1')
    expect(applyFilter('qty', '2e3.5,', 5)).toBe('235')
    expect(applyFilter('qty', '1234567', 5)).toBe('12345')
  })

  it('el dinero acepta un solo punto y 2 decimales', () => {
    expect(applyFilter('money', '20,555', 9)).toBe('20.55')
    expect(applyFilter('money', '1.2.3', 9)).toBe('1.23')
    expect(applyFilter('money', '-$15', 9)).toBe('15')
  })

  it('la identificación depende del tipo', () => {
    const cedula = identificationFilter('cedula')
    const pasaporte = identificationFilter('pasaporte')
    expect(applyFilter(cedula.kind, '17-1003 4065x', cedula.max)).toBe('1710034065')
    expect(applyFilter(pasaporte.kind, 'ab-123 456', pasaporte.max)).toBe('AB123456')
  })

  it('nombres y búsquedas quitan símbolos peligrosos', () => {
    expect(applyFilter('name', 'María <López>; S.A.', 100)).toBe('María López S.A.')
    expect(applyFilter('email', 'ana lópez@correo.com', 50)).toBe('analpez@correo.com')
  })
})
