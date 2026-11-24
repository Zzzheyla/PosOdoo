import { AdminMessages as M } from '../../resources/messages'
import { ModelValidator } from '../ModelValidator'
import { Limits, hasRepeatedRun, isEmail, isPersonOrCompanyName } from '../textRules'

/** Mi perfil: { name, login, currentPassword, newPassword, confirm } — mismas reglas que ProfileService en la API. */
export const profileValidator = new ModelValidator()
profileValidator
  .ruleFor('name')
  .stopOnFirstFailure()
  .notEmpty(M.NameRequired)
  .minLength(Limits.nameMin, M.NameTooShort)
  .maxLength(Limits.nameMax, M.NameTooLong)
  .must((v) => isPersonOrCompanyName(String(v).trim()), M.NameInvalid)
  .must((v) => !hasRepeatedRun(String(v).trim(), 4), M.NameRepeated)
profileValidator
  .ruleFor('login')
  .stopOnFirstFailure()
  .notEmpty(M.LoginRequired)
  .must((v) => isEmail(String(v).trim().toLowerCase()), M.LoginInvalid)
profileValidator
  .ruleFor('currentPassword')
  .stopOnFirstFailure()
  .notEmpty(M.CurrentPasswordRequired)
  .maxLength(Limits.passwordMax, M.PasswordTooLong)
profileValidator
  .ruleFor('newPassword')
  .stopOnFirstFailure()
  .must((v) => !v || String(v).length >= Limits.passwordMin, M.PasswordTooShort)
  .maxLength(Limits.passwordMax, M.PasswordTooLong)
  .must((v) => !/\s/.test(String(v ?? '')), M.PasswordSpaces)
  .must((v, m) => !v || v !== m.currentPassword, M.NewPasswordSame)
profileValidator
  .ruleFor('confirm')
  .must((v, m) => (m.newPassword || '') === (v || ''), M.ConfirmMismatch)
