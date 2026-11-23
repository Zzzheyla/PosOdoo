import { useCallback, useMemo, useState } from 'react'

/**
 * Une un validador con un formulario (como ModelValidator.razor de NorthWind):
 * - al modificar un campo se muestran solo los errores de ESE campo (touch);
 * - al enviar (validateAll) se muestran todos y se devuelve si se puede continuar.
 */
export function useModelValidation(validator, model) {
  const [touched, setTouched] = useState(() => new Set())
  const [submitted, setSubmitted] = useState(false)
  const result = useMemo(() => validator.validate(model), [validator, model])

  const visible = (property) => submitted || [...touched].some((t) => property === t || property.startsWith(`${t}.`) || property.startsWith(`${t}[`))
  const errorsFor = (property) => result.errors.filter((e) => e.property === property && visible(e.property)).map((e) => e.message)

  const touch = useCallback((property) => setTouched((t) => (t.has(property) ? t : new Set(t).add(property))), [])
  const validateAll = () => {
    setSubmitted(true)
    return result.isValid
  }
  const reset = useCallback(() => {
    setTouched(new Set())
    setSubmitted(false)
  }, [])

  return {
    isValid: result.isValid,
    errors: result.errors,
    visibleErrors: result.errors.filter((e) => visible(e.property)),
    errorsFor,
    touch,
    validateAll,
    reset,
    submitted,
  }
}
