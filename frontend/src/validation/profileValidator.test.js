import { describe, expect, it } from 'vitest'
import { profileValidator } from './validators/profileValidator'

const ok = { name: 'María Sánchez', login: 'maria@posodoo.local', currentPassword: 'maria12345', newPassword: '', confirm: '' }
const errs = (m) => profileValidator.validate(m).errors.map((e) => e.property)

describe('profileValidator', () => {
  it('acepta datos válidos sin contraseña nueva', () => expect(profileValidator.validate(ok).isValid).toBe(true))
  it('exige la contraseña actual', () => expect(errs({ ...ok, currentPassword: '' })).toContain('currentPassword'))
  it('rechaza correo inválido', () => expect(errs({ ...ok, login: 'maria' })).toContain('login'))
  it('rechaza contraseña nueva corta o con espacios', () => {
    expect(errs({ ...ok, newPassword: 'corta', confirm: 'corta' })).toContain('newPassword')
    expect(errs({ ...ok, newPassword: 'con espacio1', confirm: 'con espacio1' })).toContain('newPassword')
  })
  it('rechaza nueva igual a la actual', () =>
    expect(errs({ ...ok, newPassword: 'maria12345', confirm: 'maria12345' })).toContain('newPassword'))
  it('exige que la confirmación coincida', () =>
    expect(errs({ ...ok, newPassword: 'clave98765', confirm: 'otra98765' })).toContain('confirm'))
  it('acepta cambio completo', () =>
    expect(profileValidator.validate({ ...ok, newPassword: 'clave98765', confirm: 'clave98765' }).isValid).toBe(true))
})
