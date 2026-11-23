import { describe, expect, it } from 'vitest'
import { ErrorKind } from '../../application/OperationError'
import { describeError } from '../../presentation/viewmodels/errorMessages'
import { createHttpClient } from './httpClient'

const json = (status, body) => ({ ok: status < 400, status, text: async () => JSON.stringify(body) })

function client(fetchImpl) {
  return createHttpClient({ baseUrl: 'http://localhost:5080', tokenStorage: { getToken: () => 't' }, fetchImpl })
}

describe('P08 · Errores comprensibles cuando falla la API .NET', () => {
  it('API apagada: mensaje claro de conexión, reintentable', async () => {
    const http = client(async () => {
      throw new TypeError('Failed to fetch')
    })
    const error = await http.request('GET', '/api/products').catch((e) => e)

    expect(error.kind).toBe(ErrorKind.Unavailable)
    expect(error.retryable).toBe(true)
    const view = describeError(error)
    expect(view.title).toBe('Sin conexión con el servidor')
    expect(view.messages[0]).toContain('No se pudo conectar con el servidor del POS')
    expect(view.messages[0]).not.toContain('Failed to fetch') // sin jerga técnica
  })

  it('400 de validación: muestra cada mensaje del servidor', async () => {
    const http = client(async () =>
      json(400, { title: 'Datos no válidos', detail: 'Corrija los errores', errors: [{ propertyName: 'Lines[0].Quantity', message: 'La cantidad debe ser mayor que cero.' }] }),
    )
    const error = await http.request('POST', '/api/sales', { body: {} }).catch((e) => e)

    expect(error.kind).toBe(ErrorKind.Validation)
    expect(describeError(error).messages).toEqual(['La cantidad debe ser mayor que cero.'])
  })

  it('503 con idempotencyKey: venta sin confirmar, se ofrece reintentar', async () => {
    const http = client(async () =>
      json(503, { title: 'Resultado no confirmado', detail: 'No se pudo confirmar si la venta quedó registrada en Odoo.', idempotencyKey: 'k', retryable: true }),
    )
    const error = await http.request('POST', '/api/sales', { body: {} }).catch((e) => e)

    expect(error.kind).toBe(ErrorKind.Uncertain)
    const view = describeError(error)
    expect(view.title).toBe('Venta sin confirmar')
    expect(view.retryable).toBe(true)
  })

  it('500 sin cuerpo: mensaje genérico, nunca una traza', async () => {
    const http = client(async () => ({ ok: false, status: 500, text: async () => '' }))
    const error = await http.request('GET', '/api/sales').catch((e) => e)

    expect(error.kind).toBe(ErrorKind.Unknown)
    expect(describeError(error).messages[0]).toBe('Ocurrió un error inesperado. Intente más tarde.')
  })

  it('envía el token y la clave de idempotencia en los encabezados', async () => {
    let seen
    const http = client(async (url, init) => {
      seen = init.headers
      return json(201, { ok: true })
    })
    await http.request('POST', '/api/sales', { body: {}, headers: { 'Idempotency-Key': 'abc' } })
    expect(seen.Authorization).toBe('Bearer t')
    expect(seen['Idempotency-Key']).toBe('abc')
  })

  it('403: acceso denegado con el mensaje del servidor', async () => {
    const http = client(async () => json(403, { title: 'Acceso denegado', detail: 'Solo puede consultar las ventas que usted registró.' }))
    const error = await http.request('GET', '/api/sales/9').catch((e) => e)

    expect(error.kind).toBe(ErrorKind.Forbidden)
    expect(describeError(error)).toMatchObject({ title: 'Acceso denegado', messages: ['Solo puede consultar las ventas que usted registró.'] })
  })
})


describe('Bloqueo de usuarios desde Odoo', () => {
  it('un 401 cierra la sesión y entrega el motivo que dio la API', async () => {
    let reason
    const http = createHttpClient({
      baseUrl: '',
      tokenStorage: { getToken: () => 't' },
      fetchImpl: async () => json(401, { title: 'Sesión finalizada', detail: 'Su cuenta fue bloqueada en Odoo.' }),
      onUnauthorized: (r) => { reason = r },
    })
    const error = await http.request('GET', '/api/sales').catch((e) => e)

    expect(error.kind).toBe(ErrorKind.Unauthorized)
    expect(reason).toBe('Su cuenta fue bloqueada en Odoo.')
  })
})
