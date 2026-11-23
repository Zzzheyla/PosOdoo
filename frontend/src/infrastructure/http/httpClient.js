import { ErrorKind, OperationError } from '../../application/OperationError'

/**
 * Cliente HTTP compartido por los gateways. Es el ÚNICO lugar que conoce fetch y los códigos HTTP:
 * traduce ProblemDetails de la API .NET a OperationError (P08).
 */
export function createHttpClient({ baseUrl, tokenStorage, fetchImpl = (...args) => fetch(...args), onUnauthorized }) {
  async function request(method, path, options = {}) {
    const response = await send(method, path, options)
    const text = await response.text()
    const data = text ? safeParse(text) : null
    if (!response.ok) fail(response, data, options.auth ?? true)
    return data
  }

  /** Descarga un archivo (por ejemplo, el PDF de una venta) con el mismo token y los mismos errores en español. */
  async function download(path, options = {}) {
    const response = await send('GET', path, { ...options, headers: { Accept: 'application/pdf, application/json' } })
    if (!response.ok) {
      const text = await response.text()
      fail(response, text ? safeParse(text) : null, options.auth ?? true)
    }
    const disposition = response.headers?.get?.('Content-Disposition') ?? ''
    const fileName = /filename="?([^";]+)"?/i.exec(disposition)?.[1] ?? 'documento.pdf'
    return { blob: await response.blob(), fileName }
  }

  function fail(response, data, auth) {
    if (response.status === 401 && auth) onUnauthorized?.(data?.detail)
    throw toOperationError(response.status, data)
  }

  async function send(method, path, { query, body, headers = {}, auth = true } = {}) {
    const url = new URL(baseUrl + path, globalThis.location?.origin ?? 'http://localhost')
    for (const [key, value] of Object.entries(query ?? {})) {
      if (value !== undefined && value !== null && value !== '') url.searchParams.set(key, String(value))
    }

    const finalHeaders = { Accept: 'application/json', ...headers }
    if (body !== undefined) finalHeaders['Content-Type'] = 'application/json'
    const token = auth ? tokenStorage?.getToken() : null
    if (token) finalHeaders.Authorization = `Bearer ${token}`

    try {
      return await fetchImpl(url, {
        method,
        headers: finalHeaders,
        body: body !== undefined ? JSON.stringify(body) : undefined,
      })
    } catch {
      // Sin respuesta: la API .NET está apagada o no hay red.
      throw new OperationError({
        kind: ErrorKind.Unavailable,
        message: `No se pudo conectar con el servidor del POS${baseUrl ? ` (${baseUrl})` : ''}. Verifique que la API esté en ejecución e intente de nuevo.`,
        retryable: true,
      })
    }
  }

  return { request, download }
}

function safeParse(text) {
  try {
    return JSON.parse(text)
  } catch {
    return null
  }
}

export function toOperationError(status, problem) {
  const fieldErrors = {}
  if (Array.isArray(problem?.errors)) {
    for (const item of problem.errors) {
      const key = item.propertyName ?? item.PropertyName ?? ''
      const message = item.message ?? item.Message
      if (message) (fieldErrors[key] ||= []).push(message)
    }
  }

  const detail = problem?.detail
  const title = problem?.title ?? ''
  const base = { title, fieldErrors, retryable: Boolean(problem?.retryable) }

  if (status === 400) return new OperationError({ ...base, kind: ErrorKind.Validation, message: detail || 'Revise los datos ingresados.' })
  if (status === 401)
    return new OperationError({ ...base, kind: ErrorKind.Unauthorized, message: detail || 'Su sesión expiró. Vuelva a iniciar sesión.' })
  if (status === 403)
    return new OperationError({ ...base, kind: ErrorKind.Forbidden, message: detail || 'No tiene permiso para realizar esta operación.' })
  if (status === 404) return new OperationError({ ...base, kind: ErrorKind.NotFound, message: detail || 'No se encontró la información solicitada.' })
  if (status === 409) return new OperationError({ ...base, kind: ErrorKind.Conflict, message: detail || 'La operación no se puede realizar en este momento.' })
  if (status === 503 && problem?.idempotencyKey)
    return new OperationError({
      ...base,
      kind: ErrorKind.Uncertain,
      retryable: true,
      message: detail || 'No se pudo confirmar si la venta quedó registrada. Reintente la misma venta.',
    })
  if (status === 502) return new OperationError({ ...base, kind: ErrorKind.Rejected, message: detail || 'Odoo rechazó la operación.' })
  if (status === 503)
    return new OperationError({ ...base, kind: ErrorKind.Unavailable, retryable: true, message: detail || 'El servicio no está disponible. Intente de nuevo.' })
  return new OperationError({ ...base, kind: ErrorKind.Unknown, message: detail || 'Ocurrió un error inesperado. Intente más tarde.' })
}
