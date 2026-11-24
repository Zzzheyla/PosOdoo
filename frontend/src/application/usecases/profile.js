import { ErrorKind, OperationError } from '../OperationError'
import { profileValidator } from '../../validation/validators/profileValidator'

/** @param {{ profileGateway: { get: Function, update: Function } }} deps */
export function createProfile({ profileGateway }) {
  return {
    get: () => profileGateway.get(),
    async update(form) {
      const result = profileValidator.validate(form)
      if (!result.isValid) {
        throw new OperationError({ kind: ErrorKind.Validation, message: result.errors[0].message,
          fieldErrors: { form: result.errors.map((e) => e.message) } })
      }
      return profileGateway.update({
        name: form.name.trim(),
        login: form.login.trim().toLowerCase(),
        currentPassword: form.currentPassword,
        newPassword: form.newPassword || null,
      })
    },
  }
}
