import { AdminMessages as M } from '../../resources/messages'
import { ModelValidator } from '../ModelValidator'
import { Limits, hasRepeatedRun, isPersonOrCompanyName } from '../textRules'

/** Edición de usuario: { name, password } — la contraseña es opcional (vacía = no se cambia). */
export const editUserValidator = new ModelValidator()
editUserValidator
  .ruleFor('name')
  .stopOnFirstFailure()
  .notEmpty(M.NameRequired)
  .minLength(Limits.nameMin, M.NameTooShort)
  .maxLength(Limits.nameMax, M.NameTooLong)
  .must((v) => isPersonOrCompanyName(String(v).trim()), M.NameInvalid)
  .must((v) => !hasRepeatedRun(String(v).trim(), 4), M.NameRepeated)
editUserValidator
  .ruleFor('password')
  .stopOnFirstFailure()
  .minLength(Limits.passwordMin, M.PasswordTooShort)
  .maxLength(Limits.passwordMax, M.PasswordTooLong)
  .must((v) => !/\s/.test(String(v ?? '')), M.PasswordSpaces)
