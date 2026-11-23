/**
 * Validación de modelos al estilo de NorthWind (AbstractModelValidator + IValidationRules):
 * cada validador declara reglas encadenadas por propiedad y devuelve errores { property, message }.
 * No depende de React ni de HTTP, así que se prueba con Vitest y la vista solo pinta los mensajes.
 */
export const ValidationConstraint = Object.freeze({
  AlwaysValidate: 'always',
  ValidateIfThereAreNoPreviousErrors: 'ifNoPreviousErrors',
})

const isBlank = (v) => v === undefined || v === null || (typeof v === 'string' && v.trim() === '') || (Array.isArray(v) && v.length === 0)
const text = (v) => (v === undefined || v === null ? '' : String(v))
const resolve = (message, value, model) => (typeof message === 'function' ? message(value, model) : message)

class PropertyRules {
  constructor(property, selector) {
    this.property = property
    this.selector = selector
    this.checks = []
    this.stopOnFailure = false
    this.condition = null
  }

  /** Solo se evalúa cuando la condición se cumple (por ejemplo, el correo solo si se escribió). */
  when(condition) {
    this.condition = condition
    return this
  }

  /** Al primer error de esta propiedad ya no se evalúan las demás reglas (como StopOnFirstFailure). */
  stopOnFirstFailure() {
    this.stopOnFailure = true
    return this
  }

  must(predicate, message) {
    this.checks.push({ test: (v, m) => predicate(v, m), message })
    return this
  }

  notEmpty(message) {
    return this.must((v) => !isBlank(v), message)
  }

  // Las reglas de longitud y número no se quejan del campo vacío: de eso se encarga notEmpty.
  minLength(length, message) {
    return this.must((v) => isBlank(v) || text(v).trim().length >= length, message)
  }

  maxLength(length, message) {
    return this.must((v) => isBlank(v) || text(v).length <= length, message)
  }

  length(length, message) {
    return this.must((v) => isBlank(v) || text(v).trim().length === length, message)
  }

  matches(regex, message) {
    return this.must((v) => isBlank(v) || regex.test(text(v)), message)
  }

  integer(message) {
    return this.must((v) => isBlank(v) || /^-?\d+$/.test(text(v).trim()), message)
  }

  greaterThan(limit, message) {
    return this.must((v) => isBlank(v) || Number(v) > limit, message)
  }

  greaterThanOrEqual(limit, message) {
    return this.must((v) => isBlank(v) || Number(v) >= limit, message)
  }

  lessThanOrEqual(limit, message) {
    return this.must((v) => isBlank(v) || Number(v) <= limit, message)
  }

  validate(model) {
    if (this.condition && !this.condition(model)) return []
    const value = this.selector(model)
    const errors = []
    for (const check of this.checks) {
      if (!check.test(value, model)) {
        errors.push({ property: this.property, message: resolve(check.message, value, model) })
        if (this.stopOnFailure) break
      }
    }
    return errors
  }
}

export class ModelValidator {
  constructor(constraint = ValidationConstraint.AlwaysValidate) {
    this.constraint = constraint
    this.rules = []
  }

  /** Reglas de una propiedad. selector permite leer propiedades anidadas: ruleFor('customer.name', (m) => m.customer.name). */
  ruleFor(property, selector = (model) => model?.[property]) {
    const rules = new PropertyRules(property, selector)
    this.rules.push(rules)
    return rules
  }

  /** Valida cada elemento de una colección con otro validador: errores como 'lines[0].quantity'. */
  ruleForEach(property, itemValidator, selector = (model) => model?.[property]) {
    this.rules.push({
      validate: (model) =>
        (selector(model) ?? []).flatMap((item, index) =>
          itemValidator.validate(item).errors.map((e) => ({ ...e, property: `${property}[${index}].${e.property}` })),
        ),
    })
    return this
  }

  validate(model) {
    const errors = this.rules.flatMap((rule) => rule.validate(model))
    return { isValid: errors.length === 0, errors }
  }
}

/**
 * Combina varios validadores del mismo modelo (como ModelValidatorHub): los AlwaysValidate siempre;
 * los ValidateIfThereAreNoPreviousErrors solo si los anteriores no dejaron errores.
 */
export function createValidatorHub(...validators) {
  return {
    validate(model) {
      const errors = []
      const ordered = [
        ...validators.filter((v) => v.constraint === ValidationConstraint.AlwaysValidate),
        ...validators.filter((v) => v.constraint === ValidationConstraint.ValidateIfThereAreNoPreviousErrors),
      ]
      for (const validator of ordered) {
        if (validator.constraint === ValidationConstraint.AlwaysValidate || errors.length === 0)
          errors.push(...validator.validate(model).errors)
      }
      return { isValid: errors.length === 0, errors }
    },
  }
}
