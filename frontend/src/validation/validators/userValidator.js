import { AdminMessages as M } from '../../resources/messages'
import { ModelValidator } from '../ModelValidator'
import { Limits, hasRepeatedRun, isEmail, isPersonOrCompanyName } from '../textRules'

/** Alta de usuario: { name, login, password, role } — mismas reglas que UserAdminService en la API. */
export const userValidator = new ModelValidator()
userValidator
  .ruleFor('name')
  .stopOnFirstFailure()
  .notEmpty(M.NameRequired)
  .minLength(Limits.nameMin, M.NameTooShort)
  .maxLength(Limits.nameMax, M.NameTooLong)
  .must((v) => isPersonOrCompanyName(String(v).trim()), M.NameInvalid)
  .must((v) => !hasRepeatedRun(String(v).trim(), 4), M.NameRepeated)
userValidator
  .ruleFor('login')
  .stopOnFirstFailure()
  .notEmpty(M.LoginRequired)
  .must((v) => isEmail(String(v).trim().toLowerCase()), M.LoginInvalid)
userValidator
  .ruleFor('password')
  .stopOnFirstFailure()
  .notEmpty(M.PasswordRequired)
  .minLength(Limits.passwordMin, M.PasswordTooShort)
  .maxLength(Limits.passwordMax, M.PasswordTooLong)
  .must((v) => !/\s/.test(String(v)), M.PasswordSpaces)
userValidator
  .ruleFor('role')
  .notEmpty(M.RoleRequired)
