import { productValidator } from '../../validation/validators/productValidator'
import { userValidator } from '../../validation/validators/userValidator'
import { ErrorKind, OperationError } from '../OperationError'

/** Tareas del administrador. Valida en el cliente con las mismas reglas de la API antes de enviar. */
export function createAdministration({ adminGateway }) {
  return {
    users: () => adminGateway.users(),
    cajas: () => adminGateway.cajas(),
    async createUser(form) {
      const result = userValidator.validate(form)
      if (!result.isValid) {
        throw new OperationError({ kind: ErrorKind.Validation, message: result.errors[0].message,
          fieldErrors: { form: result.errors.map((e) => e.message) } })
      }
      return adminGateway.createUser({
        name: form.name.trim(),
        login: form.login.trim().toLowerCase(),
        password: form.password,
        role: form.role,
        cajaId: form.role === 'Cajero' && form.cajaId ? Number(form.cajaId) : null,
      })
    },
    searchProducts: (text) => adminGateway.searchProducts(text),
    async createProduct(form) {
      const result = productValidator.validate(form)
      if (!result.isValid) {
        throw new OperationError({ kind: ErrorKind.Validation, message: result.errors[0].message,
          fieldErrors: { form: result.errors.map((e) => e.message) } })
      }
      return adminGateway.createProduct({
        name: form.name.trim().replace(/\s+/g, ' '),
        code: form.code.trim().toUpperCase(),
        barcode: form.barcode.trim() || null,
        price: Number(form.price),
        categoryId: form.categoryId ? Number(form.categoryId) : null,
        initialStock: form.initialStock === '' ? null : Number(form.initialStock),
      })
    },
    setStock: (id, quantity) => adminGateway.setStock(id, Number(quantity)),
    setRole: (id, role) => adminGateway.setRole(id, role),
    setActive: (id, active) => adminGateway.setActive(id, active),
    assignCaja: (id, cajaId) => adminGateway.assignCaja(id, cajaId),
  }
}
