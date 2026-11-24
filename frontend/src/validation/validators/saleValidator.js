import { validateIdentification } from '../../domain/identification'
import { CustomerMessages as C, SaleMessages as M } from '../../resources/messages'
import { ModelValidator } from '../ModelValidator'
import { Limits, hasRepeatedRun, isEmail, isMoney, isPersonOrCompanyName } from '../textRules'

/**
 * Venta antes de cobrar. Modelo:
 * { lines: [{ name, quantity (texto), unitPrice }], paymentMethodId, paymentType, cashReceived (texto),
 *   total, hasDiscount, sessionOpen, customer: { mode, type, number, name, email, lookupStatus } }
 * Si hay errores, el botón Cobrar no envía nada a la API (RN-01, RN-02).
 */
export const saleLineValidator = new ModelValidator()
saleLineValidator
  .ruleFor('quantity')
  .stopOnFirstFailure()
  .notEmpty(M.QuantityRequired)
  .integer(M.QuantityInteger)
  .greaterThan(0, M.QuantityGreaterThanZero)
  .lessThanOrEqual(Limits.quantityMax, M.QuantityMax)
// Stock de Odoo: no se vende más de lo que hay (la API lo vuelve a comprobar al guardar).
saleLineValidator
  .ruleFor('quantity')
  .when((m) => m.stock != null && /^\d+$/.test(String(m.quantity)) && Number(m.quantity) > 0)
  .must((v, m) => Number(v) <= m.stock, (v, m) => (m.stock <= 0 ? M.StockOut : M.StockExceeded(m.stock)))
saleLineValidator.ruleFor('unitPrice').greaterThanOrEqual(0, M.PriceNegative)

const identified = (m) => m.customer?.mode === 'identified'
const newCustomer = (m) => identified(m) && m.customer.lookupStatus === 'notfound'
const payingCash = (m) => m.paymentType === 'cash' && String(m.cashReceived ?? '') !== ''

export const saleValidator = new ModelValidator()
saleValidator.ruleFor('sessionOpen').must((v) => v === true, M.SessionRequired)
saleValidator.ruleFor('lines').notEmpty(M.LinesRequired)
saleValidator.ruleForEach('lines', saleLineValidator)
saleValidator.ruleFor('paymentMethodId').notEmpty(M.PaymentRequired)
saleValidator
  .ruleFor('cashReceived')
  .when(payingCash)
  .stopOnFirstFailure()
  .must(isMoney, M.CashInvalid)
  .lessThanOrEqual(Limits.cashMax, M.CashTooHigh)
  // Con descuento el total final lo calcula la API, así que no se compara aquí.
  .must((v, m) => m.hasDiscount || Number(v) + 1e-9 >= m.total, M.CashNotEnough)

saleValidator
  .ruleFor('customer.number', (m) => m.customer?.number)
  .when(identified)
  .must((v, m) => !validateIdentification(m.customer.type, v), (v, m) => validateIdentification(m.customer.type, v))
saleValidator
  .ruleFor('customer.lookup', (m) => m.customer?.lookupStatus)
  .when((m) => identified(m) && !validateIdentification(m.customer.type, m.customer.number))
  .must((v) => v !== 'error', C.LookupFailed)
  .must((v) => v === 'found' || v === 'notfound' || v === 'error', C.LookupPending)
saleValidator
  .ruleFor('customer.name', (m) => m.customer?.name?.trim())
  .when(newCustomer)
  .stopOnFirstFailure()
  .notEmpty(C.NameRequired)
  .minLength(Limits.nameMin, C.NameTooShort)
  .maxLength(Limits.nameMax, C.NameTooLong)
  .must(isPersonOrCompanyName, C.NameInvalidChars)
  .must((v) => !hasRepeatedRun(v, 4), C.NameRepeated)
saleValidator
  .ruleFor('customer.email', (m) => m.customer?.email?.trim())
  .when((m) => newCustomer(m) && m.customer.email?.trim())
  .stopOnFirstFailure()
  .maxLength(Limits.emailMax, C.EmailTooLong)
  .must(isEmail, C.EmailInvalid)
