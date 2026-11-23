import { LoginMessages as M } from '../../resources/messages'
import { ModelValidator } from '../ModelValidator'
import { Limits, isEmail } from '../textRules'

/** Login: { login, password } — mismas reglas que LoginInteractor en la API. */
export const loginValidator = new ModelValidator()
loginValidator
  .ruleFor('login')
  .stopOnFirstFailure()
  .notEmpty(M.EmailRequired)
  .maxLength(Limits.emailMax, M.EmailTooLong)
  .must((v) => isEmail(String(v).trim()), M.EmailInvalid)
loginValidator
  .ruleFor('password')
  .stopOnFirstFailure()
  .notEmpty(M.PasswordRequired)
  .maxLength(Limits.passwordMax, M.PasswordTooLong)
