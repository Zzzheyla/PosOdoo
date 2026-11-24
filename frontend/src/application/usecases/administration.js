import { editUserValidator } from '../../validation/validators/editUserValidator'
import { productValidator } from '../../validation/validators/productValidator'
import { userValidator } from '../../validation/validators/userValidator'
import { ErrorKind, OperationError } from '../OperationError'

export const CAJA_NAME_MIN = 3
export const CAJA_NAME_MAX = 30

/** Nombre de una caja: 3 a 30 caracteres, letras, números y espacios. Devuelve el mensaje de error o null. */
export function cajaNameError(name) {
  if (!name) return 'Ingrese el nombre de la caja.'
  if (name.length < CAJA_NAME_MIN) return `El nombre debe tener al menos ${CAJA_NAME_MIN} caracteres.`
  if (name.length > CAJA_NAME_MAX) return `El nombre admite como máximo ${CAJA_NAME_MAX} caracteres.`
  if (!/^[\p{L}0-9 ]+$/u.test(name)) return 'El nombre solo admite letras, números y espacios.'
  if (/(.)\1{3,}/iu.test(name)) return 'El nombre no puede repetir el mismo carácter 4 veces seguidas.'
  return null
}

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
    async createCaja(name) {
      const clean = String(name ?? '').trim().replace(/\s+/g, ' ')
      const error = cajaNameError(clean)
      if (error) throw new OperationError({ kind: ErrorKind.Validation, message: error, fieldErrors: { name: [error] } })
      return adminGateway.createCaja(clean)
    },
    async updateUser(id, form) {
      const result = editUserValidator.validate(form)
      if (!result.isValid) {
        throw new OperationError({ kind: ErrorKind.Validation, message: result.errors[0].message,
          fieldErrors: { form: result.errors.map((e) => e.message) } })
      }
      return adminGateway.updateUser(id, { name: form.name.trim(), password: form.password || null })
    },
    deleteCaja: (id) => adminGateway.deleteCaja(id),
    closeCaja: (id) => adminGateway.closeCaja(id),
    openCaja: (id) => adminGateway.openCaja(id),
    async updateProduct(id, form) {
      const result = productValidator.validate(form)
      if (!result.isValid) {
        throw new OperationError({ kind: ErrorKind.Validation, message: result.errors[0].message,
          fieldErrors: { form: result.errors.map((e) => e.message) } })
      }
      return adminGateway.updateProduct(id, {
        name: form.name.trim().replace(/\s+/g, ' '),
        code: form.code.trim().toUpperCase(),
        barcode: form.barcode.trim() || null,
        price: Number(form.price),
        categoryId: form.categoryId ? Number(form.categoryId) : null,
      })
    },
    deleteProduct: (id) => adminGateway.deleteProduct(id),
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
