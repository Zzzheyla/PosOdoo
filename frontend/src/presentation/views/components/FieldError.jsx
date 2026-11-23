/** Mensajes de validación debajo de un campo (como <ValidationMessage For=...> de NorthWind). */
export default function FieldError({ messages, id }) {
  if (!messages?.length) return null
  return (
    <div id={id} className="invalid-feedback d-block" role="alert">
      {messages.map((m) => (
        <div key={m}><i className="bi bi-exclamation-circle me-1" />{m}</div>
      ))}
    </div>
  )
}
