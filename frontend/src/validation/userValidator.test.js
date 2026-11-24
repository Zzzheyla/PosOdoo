import { describe, expect, it } from 'vitest'
import { userValidator } from './validators/userValidator'

const valid = { name: 'Luis Mora', login: 'luis.mora@posodoo.local', password: 'luis12345', role: 'Cajero' }
const errorsOf = (patch) => userValidator.validate({ ...valid, ...patch }).errors.map((e) => e.property)

describe('alta de usuario', () => {
  it('acepta datos correctos', () => expect(userValidator.validate(valid).isValid).toBe(true))
  it('rechaza nombre vacío, corto o con símbolos', () => {
    expect(errorsOf({ name: '' })).toContain('name')
    expect(errorsOf({ name: 'ab' })).toContain('name')
    expect(errorsOf({ name: 'Luis <script>' })).toContain('name')
  })
  it('rechaza un correo mal escrito', () => expect(errorsOf({ login: 'luis@' })).toContain('login'))
  it('exige 8 caracteres y sin espacios en la contraseña', () => {
    expect(errorsOf({ password: 'corta' })).toContain('password')
    expect(errorsOf({ password: 'con espacio 123' })).toContain('password')
    expect(errorsOf({ password: '' })).toContain('password')
  })
  it('exige elegir un rol', () => expect(errorsOf({ role: '' })).toContain('role'))
})

import { editUserValidator } from './validators/editUserValidator'

describe('edición de usuario', () => {
  const ok = (patch) => editUserValidator.validate({ name: 'Luis Mora', password: '', ...patch }).errors.map((e) => e.property)
  it('la contraseña es opcional', () => expect(ok({})).toEqual([]))
  it('valida el nombre y, si se escribe, la contraseña', () => {
    expect(ok({ name: '' })).toContain('name')
    expect(ok({ password: 'corta' })).toContain('password')
    expect(ok({ password: 'con espacio 1' })).toContain('password')
    expect(ok({ password: 'larga12345' })).toEqual([])
  })
})
