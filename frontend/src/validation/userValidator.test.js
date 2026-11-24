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
