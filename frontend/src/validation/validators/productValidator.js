import { ProductAdminMessages as M } from '../../resources/messages'
import { ModelValidator } from '../ModelValidator'
import { Limits, hasRepeatedRun, isMoney } from '../textRules'

/** Alta de producto: { name, code, barcode, price, initialStock } — mismas reglas que ProductAdminService en la API. */
export const productValidator = new ModelValidator()
productValidator
  .ruleFor('name')
  .stopOnFirstFailure()
  .notEmpty(M.NameRequired)
  .minLength(Limits.nameMin, M.NameTooShort)
  .must((v) => /^[\p{L} ]+$/u.test(String(v).trim()), M.NameInvalid)
  .must((v) => !hasRepeatedRun(String(v).trim(), 4), M.NameRepeated)
productValidator
  .ruleFor('code')
  .stopOnFirstFailure()
  .notEmpty(M.CodeRequired)
  .must((v) => /^[A-Za-z0-9/_-]+$/.test(String(v).trim()), M.CodeInvalid)
productValidator
  .ruleFor('barcode')
  .must((v) => String(v ?? '').trim() === '' || /^[0-9]+$/.test(String(v).trim()), M.BarcodeInvalid)
productValidator
  .ruleFor('price')
  .stopOnFirstFailure()
  .notEmpty(M.PriceRequired)
  .must((v) => isMoney(String(v)), M.PriceInvalid)
  .must((v) => Number(v) > 0, M.PriceZero)
  .must((v) => Number(v) <= Limits.priceMax, M.PriceTooHigh)
productValidator
  .ruleFor('initialStock')
  .stopOnFirstFailure()
  .must((v) => v === '' || v === undefined || /^[0-9]+$/.test(String(v)), M.StockInvalid)
  .must((v) => v === '' || v === undefined || Number(v) <= Limits.stockMax, M.StockTooHigh)
